# MediaLib

Application de gestion de médiathèque : API REST ASP.NET Core 10 + Blazor Web App (WebAssembly).

## Projets
- MediaLib.Api : API, EF Core (SQLite), Identity, JWT
- MediaLib.Shared : DTO partagés
- MediaLib.Web / MediaLib.Web.Client : interface Blazor

## Lancer
1. SDK .NET 10 requis.
2. (si besoin) `cd MediaLib.Api && dotnet user-secrets set "Jwt:Key" "<clé de 32+ caractères>"`
3. Démarrer `MediaLib.Api` et `MediaLib.Web` ensemble (Visual Studio : plusieurs projets de démarrage).
4. API : https://localhost:7140/scalar/v1

La base SQLite est créée et remplie automatiquement au premier lancement.

## Comptes de test
| Rôle | E-mail | Mot de passe |
|---|---|---|
| Membre | membre@medialib.tn | Membre123 |
| Bibliothécaire | biblio@medialib.tn | Biblio123 |
| Admin | admin@medialib.tn | Admin1234 |

## Choix de sécurité
- Access token JWT (15 min) gardé en mémoire ; refresh token (7 j) dans localStorage,
  haché en base, avec rotation et détection de réutilisation.
- Risque XSS : un script injecté pourrait lire le refresh token (atténué par l'échappement
  Blazor, la durée courte et la rotation). Risque CSRF : nul, le jeton est envoyé dans
  l'en-tête Authorization et non par cookie.
- Alternative en production : cookie HttpOnly via un BFF.
- Rate limiting sur /api/auth/*, verrouillage après 5 échecs.

## Limites connues
- Un access token reste valable jusqu'à 15 min après un changement de rôle ou une désactivation.
- Deux onglets ouverts simultanément peuvent révoquer la session (réutilisation du refresh token).
