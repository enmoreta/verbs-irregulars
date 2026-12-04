# Estudiar (VerbsIrregulars)

App Blazor WebAssembly (PWA, .NET 10) perquè una nena practiqui per als exàmens. S'instal·la al Chromebook des de GitHub Pages i funciona sense connexió.

- Publicada a https://enmoreta.github.io/verbs-irregulars/ amb `.github/workflows/pages.yml`, que s'executa a cada push a `main`. El workflow té dues feines (compilar i desplegar); si es fa en una sola, el desplegament falla de tant en tant perquè no troba el paquet.
- `global.json` fixa l'SDK 10. Al PC també hi ha l'11, i si es barregen les versions, el servidor de desenvolupament dona 404 als fitxers `_framework`.

## Dades

- Model genèric: Matèria → Activitat (columnes configurables, cadascuna marcada com a «pista» o no) → Examen → Fitxa (un valor per columna). Codi a `Models/Models.cs` i `Services/JsonStore.cs`.
- Les dades viuen al `localStorage` de cada navegador. Les de `wwwroot/data/*.json` manen. Quan `data/versio.json` té una versió més alta que la que el navegador té guardada (`versio-dades`), les dades d'aquell navegador se substitueixen senceres. Si la versió no canvia, es mantenen les edicions locals.
- Si un navegador encara no té `versio-dades` (aparells d'abans de la publicació), la primera arrencada barreja com abans (clau `inclosos-vistos`), per no perdre res.
- L'administrador edita des de l'app i prem **Publicar** (`Pages/Publicar.razor`, `Services/Publicador.cs`). L'app fa un sol commit a `main` amb l'API de GitHub, amb tots els fitxers de `wwwroot/data` i una versió nova (data i hora UTC). El workflow ho desplega. El token (un fine-grained amb Contents read/write només per a aquest repositori) es guarda només al `localStorage` d'aquell navegador.
- Si s'editen els JSON a mà, cal pujar també el número de `versio.json`; si no, els aparells no les agafen. Després d'una publicació des de l'app, cal fer `git pull` abans de fer cap commit local.
- `JsonStore.MigrarVersioVerbs` converteix el format antic (claus `verbs`/`examens`). Cal mantenir-lo mentre hi pugui haver aparells sense actualitzar.

## Regles del joc (`Pages/Joc.razor`)

- Valors amb opcions "a/b": cal escriure-les totes, en qualsevol ordre i amb qualsevol separador. A les columnes amb `QualsevolOpcio` (Traducció), n'hi ha prou amb una.
- Valor "-": és correcte en blanc o amb guions, i aquest camp mai no surt com a pista.
- No té en compte majúscules ni accents.
- El focus va al botó Següent amb un petit retard; si no, un sol Enter valida i passa a la fitxa següent alhora.

## Manteniment

- Matèries, Fitxes, Exàmens i Còpia de dades estan protegides amb contrasenya. El codi només en guarda el hash SHA-256 (`Services/Bloqueig.cs`). El repositori és públic: no hi escriguis mai la contrasenya en text.

## Treballar-hi

- Els commits i els push els fa l'usuari: com a molt, suggereix el missatge.
- Per provar: `dotnet run --launch-profile http` (http://localhost:5133). En acabar, atura sempre el servidor de proves. Corre com a `dotnet` (blazor-devserver), no com a `VerbsIrregulars`, i si queda engegat ocupa el port i Visual Studio falla.
- Tot el que és d'aquest projecte va dins d'aquesta carpeta. A `_antic/` hi ha la primera versió (Blazor Server), d'abans del git.
