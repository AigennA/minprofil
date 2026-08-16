# Motiveringar – Säkra en trasig .NET-inloggning

Branch: `sakra-inloggningen`. En commit per åtgärdad brist. Varje brist är
verifierad i ordningen attackera → åtgärda → attackera igen.

## Brist 1 – SQL-injektion i inloggningen

Problemet var att inloggningsfrågan i `AppDatabase.Login` byggdes med
strängkonkatenering, så att det som skrevs i användarnamnsfältet blev en del av
själva SQL-koden. Därför kunde indata som `' OR '1'='1' --` ändra frågans logik
och logga in utan giltigt lösenord, vilket hör till OWASP A05:2025 Injection.
Jag bytte till en parametriserad fråga där användarnamn och lösenord skickas som
parametrar, skilda från SQL-texten. Det passar den här koden eftersom de andra
metoderna i `AppDatabase` redan använder samma mönster, så lösningen blir
konsekvent och kräver inget nytt bibliotek. Jag övervägde att i stället filtrera
bort apostrofer, men valde bort det eftersom det bara stoppar det enklaste
angreppet, missar andra varianter och dessutom går sönder för giltiga namn som
O'Brien – parametrisering löser både säkerheten och funktionen samtidigt.

## Brist 2 – Stored XSS i profiltexten

Problemet var att profiltexten renderades med `@((MarkupString)...)`, vilket
skriver ut värdet som rå HTML, så att en sparad `<script>`-tagg kördes hos alla
som såg profilen. Det är en lagrad Cross-Site Scripting och hör till OWASP
A05:2025 Injection. Jag åtgärdade det genom att rendera värdet som vanlig text
(`@user.Presentation`), så att Blazor HTML-kodar innehållet automatiskt, och
gjorde samma ändring på både profilsidan och medlemssidan eftersom samma värde
skrevs ut på båda. Det passar koden eftersom presentationen är fritext som inte
behöver innehålla HTML, så den enklaste och säkraste lösningen är att sluta tolka
den som markup. Jag övervägde att tillåta viss formatering och rensa texten med
HtmlSanitizer, men valde bort det eftersom det lägger till ett beroende och en ny
felkälla utan att fylla något faktiskt behov här.

## Brist 3 – Osäkra sessionscookies

Problemet var att sessionscookien sattes utan skyddsflaggor, så att JavaScript
kunde läsa den, att den kunde skickas i klartext och att den följde med vid anrop
från andra webbplatser. Det hör till OWASP A02:2025 Security Misconfiguration.
Jag satte `HttpOnly`, `Secure` och `SameSite=Strict` på cookien där den skapas
vid inloggning. `HttpOnly` hänger särskilt ihop med Brist 2, eftersom den hindrar
att ett XSS-skript läser sessionen, medan `Secure` skyddar överföringen och
`SameSite` skyddar mot CSRF. Valet passar koden eftersom cookien redan sätts på
ett enda ställe, så det räckte att komplettera det anropet med `CookieOptions`.
Jag övervägde `SameSite=Lax` men valde `Strict`, eftersom appen inte har något
flöde där sessionen behöver följa med från en annan webbplats – då ger det
striktare värdet bättre skydd utan att försämra funktionen.

## Brist 4 – Sessionen invalideras inte vid utloggning

Problemet var att utloggningen bara tog bort cookien i webbläsaren men lämnade
sessionen kvar giltig på servern, så att ett kopierat token kunde spelas upp igen
och ge åtkomst efter utloggning. Det hör till OWASP A07:2025 Authentication
Failures. Jag lät utloggningen läsa token från cookien och anropa
`SessionStore.Invalidate`, så att sessionen faktiskt tas bort på serversidan, och
gav dessutom varje session en livslängd på en timme. Det passar koden eftersom
`SessionStore` redan hade en `Invalidate`-metod som aldrig anropades – det som
saknades var att faktiskt använda den, plus en tidsgräns så att ett token som
blivit kvar inte gäller för alltid. Jag övervägde att bara sätta en kort
utgångstid på själva cookien, men valde bort det eftersom klienten kontrollerar
sin egen cookie; den enda pålitliga platsen att avsluta en session är på servern.

## Extrauppgift – Kontolåsning och enhetligt felmeddelande

Utan skydd kan en angripare gissa lösenord obegränsat (brute force), och olika
felmeddelanden för fel användarnamn respektive fel lösenord skulle dessutom
avslöja vilka konton som finns (user enumeration). Det hör till OWASP A07:2025
Authentication Failures. Jag lade till en `LoginThrottle` som räknar misslyckade
försök per användarnamn och låser kontot i 15 minuter efter fem försök, och
behöll samma felmeddelande oavsett om användarnamnet finns, om lösenordet är fel
eller om kontot är låst. Det passar koden eftersom inloggningen redan går via en
enda endpoint och redan svarade likadant vid alla fel, så det räckte att lägga
till en räknare och en spärr. Jag övervägde att visa ett tydligt "kontot är
låst"-meddelande, men valde bort det eftersom ett sådant meddelande i sig skulle
avslöja att kontot existerar.
