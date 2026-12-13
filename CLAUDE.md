# CLAUDE.md — Unir-PDFs-Drive

Reglas generales en `~/.claude/CLAUDE.md`. Este archivo cuenta lo propio de este repo.

## Qué es
App de consola (C#, .NET Framework 4.7.2, proyecto de estilo viejo con `packages.config`) que une en un solo PDF por mes los comprobantes que se dejan en una carpeta (pensada para una carpeta de Google Drive). Repo **público**, de 2021–2022; el 10/12/2026 se corrigió la pérdida de datos, se agregaron pruebas y CI, y se preparó el Release v1.0.0 con demo.

Flujo de `Program.Main` → `UnidorDePdfs.Unir(entrada, salida, fecha)`:
1. Lee los archivos (nivel superior) de `DirectorioDeCreacion`. Saltea y avisa los que no son `.pdf`, los PDF que no se pueden leer (0 bytes, dañados, protegidos con contraseña) y un `Respaldo.pdf` dejado por la versión vieja cuando la entrada es la carpeta de salida. Los salteados quedan en la carpeta.
2. Si no hay ningún PDF válido, no crea ni modifica nada.
3. Mes de trabajo = `fecha.AddMonths(-1)`; carpeta `<DirectorioDeSalida>\aaaa_MM`, archivo `ComprobantesMes_<M>.pdf`.
4. Une (el PDF del mes, si existe, primero) en `ComprobantesMes_<M>.pdf.tmp` con `PdfCopy` y `reader.NumberOfPages`; verifica que el temporal tenga las páginas esperadas y recién entonces reemplaza el PDF del mes (`File.Replace`/`File.Move`).
5. Solo después borra los PDF que se unieron. Si algo falla antes, borra el temporal y no toca ninguna entrada ni el PDF del mes.

Códigos de salida: `0` todo bien, `1` terminó pero salteó archivos, `2` error (no se borró nada).

Opciones (13/12/2026): `--acerca` (versión, autor, enlaces, licencia, créditos) y `--ayuda` / `-h` / `/?`. Una opción desconocida no une nada (código 2). Sin opciones, `Main` muestra `Unir-PDFs-Drive vX.Y.Z (...)`, arranca el aviso de versión en segundo plano, une y al final muestra el aviso si corresponde.

## Estructura
- `Unir-PDFs-Drive.sln` — solución.
- `UnirPdfsDrive/Program.cs` — lee la configuración, llama a `UnidorDePdfs` y muestra avisos (namespace `MergePDF`).
- `UnirPdfsDrive/UnidorDePdfs.cs` — la lógica, sin rutas fijas (recibe carpetas y fecha), para poder probarla.
- `UnirPdfsDrive/Actualizaciones.cs` — aviso de versión nueva (ver "Aviso de versión nueva").
- `UnirPdfsDrive/AcercaDe.cs` — textos de `--acerca`, `--ayuda` y la línea de inicio; versión tomada del ensamblado.
- `UnirPdfsDrive/Properties/AssemblyInfo.cs` — `AssemblyVersion("X.Y.Z")`: **único lugar de la versión** (sin `AssemblyFileVersion`, así el `.exe` tiene la misma).
- `THIRD-PARTY-NOTICES.txt` — avisos de licencia de iTextSharp y BouncyCastle (textos de sus paquetes NuGet); va en el `.zip`.
- `publicacion/publicar.ps1` y `publicacion/LEEME.txt` — arman el `.zip` del Release (ver "Release y demo").
- `UnirPdfsDrive/App.config` — `DirectorioDeCreacion` (entrada) y `DirectorioDeSalida` (salida); por defecto las dos son la misma carpeta de `G:`. `AvisarVersionNueva` (`true` por defecto; `false` apaga el aviso).
- `UnirPdfsDrive/packages.config` — iTextSharp 5.5.13.4 y BouncyCastle.Cryptography 2.7.0.
- `UnirPdfsDrive.Pruebas/` — pruebas MSTest (proyecto de estilo SDK, `net472`, `PackageReference`).
- `.github/workflows/ci.yml` — CI en `windows-latest`: restaura, compila en Release y corre las pruebas en cada push y PR a `master`.
- `docs/demo.gif` — demo para el README y el portfolio (ver "Release y demo").
- `docs/demo-sin-ia.gif` — la misma demo con el código original sin IA (rama `codigo-sin-ia-legacy`).
- `LICENSE` — texto oficial de la GNU AGPL v3 (sin modificar).
- `UnirPdfsDrive/icono.ico` — ícono de la app (16, 32, 48 y 256 px), `ApplicationIcon` del `.csproj`.
- `assets/icono.svg` — fuente del ícono (diseño propio); `assets/generar-icono.py` regenera el `.ico` (ver "Ícono").

## Compilar
Con MSBuild de Visual Studio 2022 (`C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe`):

```powershell
msbuild "Unir-PDFs-Drive.sln" -t:restore -p:RestorePackagesConfig=true
msbuild "Unir-PDFs-Drive.sln" -p:Configuration=Release
```

- El 10/12/2026 se sacó del `.csproj` la publicación y firma ClickOnce (el certificado `.pfx` nunca estuvo en el repo), así que compila con un `msbuild` común. No volver a agregar firma con certificados locales ni subir un `.pfx`.
- `dotnet build` no sirve (proyecto viejo de .NET Framework con `packages.config`). La solución mezcla ese proyecto con el de pruebas (estilo SDK): el `-t:restore` de MSBuild restaura los dos.
- iTextSharp se quedó en **5.5.13.4** a propósito: desde 5.5.13.5 el `itextsharp.dll` referencia `itext.commons`, pero el paquete no lo declara como dependencia y faltan tipos al cargarlo.
- `packages/`, `bin/` y `obj/` están en `.gitignore`.

## Pruebas
### Automáticas
Después de compilar en Release:

```powershell
dotnet test "UnirPdfsDrive.Pruebas\bin\Release\net472\UnirPdfsDrive.Pruebas.dll"
```

El CI corre estos mismos comandos (con `microsoft/setup-msbuild`).

65 pruebas (contando cada fila de datos):
- `PruebasUnidorDePdfs` (10): generan PDF inventados en una carpeta temporal y cubren los 7 casos de la tabla de abajo, PDF de 0 bytes, falla durante la unión (no borra nada), carpeta de salida distinta y corrida en enero (usa diciembre del año anterior).
- `PruebasActualizaciones`: comparación por número (1.10 > 1.9), etiquetas que no son versión (`sin-ia`, `-beta`, `-alpha`, raras), borradores y versiones previas, enlace ajeno (siempre se arma con la etiqueta), respuestas inválidas, muy anidadas o enormes, una consulta por día (aunque falle), estado dañado o imposible de guardar, pedido sin datos, sin conexión, error HTTP, redirecciones, lentitud y TLS 1.2.
- `PruebasAcercaDe`: versión del ensamblado ≥ 1.0.1, autor, enlaces, créditos y que no use caracteres que la consola (página 850) no muestra.

### A mano
Para probar el `.exe` sin tocar datos reales, montar una `G:` falsa con `subst` apuntando a una carpeta temporal, copiar `bin\Release` a otra carpeta y correr el `.exe` con la configuración por defecto (las dos claves apuntan a la misma carpeta de `G:`):

```powershell
subst G: C:\Temp\prueba-gdrive   # crear antes la subcarpeta "Mi unidad\Facturas"
# ... dejar PDF de prueba, correr el .exe, revisar el resultado ...
subst G: /D
```

Para revisar el resultado se puede cargar `BouncyCastle.Cryptography.dll` y después `itextsharp.dll` desde PowerShell 5.1 (`Add-Type`) y usar `PdfReader.NumberOfPages` y `PdfTextExtractor.GetTextFromPage`. Usar PDF inventados, nunca comprobantes reales.

### Resultado de la prueba del 10/12/2026, después del arreglo (PC, Windows 11, VS 2022)
Compilación Release OK, 10/10 pruebas automáticas OK y los mismos casos a mano con `subst`:

| Caso | Resultado |
|---|---|
| 2 PDF (1 y 2 páginas), sin PDF del mes previo | OK: 3 páginas en orden; entrada vaciada; código 0 |
| 1 PDF nuevo con PDF del mes ya existente | OK: 4 páginas, las viejas primero |
| Entrada vacía, con PDF del mes existente | OK: el PDF queda idéntico (mismo hash) |
| Entrada vacía, sin PDF del mes | OK: no crea nada (ni carpeta ni PDF) |
| Archivo `.txt` y PDF de 0 bytes en la entrada | OK: se saltean con aviso y quedan; el PDF válido se une; no queda `Respaldo.pdf`; código 1 |
| `Respaldo.pdf` de la versión vieja colgado | OK: se saltea con aviso (no se duplica) y la corrida termina bien |
| PDF con compresión completa (object streams) | OK: se copian sus 3 páginas |

### Resultado de la prueba del 10/12/2026, antes del arreglo
Corridas con PDF de prueba sin comprimir y uno con compresión completa:

| Caso | Resultado |
|---|---|
| 2 PDF (1 y 2 páginas), sin PDF del mes previo | OK: `2026_11/ComprobantesMes_11.pdf` con 3 páginas en orden; entrada vaciada |
| 1 PDF nuevo con PDF del mes ya existente | OK: 4 páginas, las viejas primero |
| Entrada vacía, con PDF del mes existente | OK: el PDF queda igual |
| Entrada vacía, sin PDF del mes | **Falla** (`The document has no pages`) y deja un PDF de 0 bytes |
| Archivo `.txt` en la entrada (o el PDF de 0 bytes anterior) | **Falla** (`PDF header signature not found`) y deja `Respaldo.pdf` |
| Corrida siguiente con `Respaldo.pdf` colgado | **Falla** siempre (`File.Copy` sin sobrescribir) hasta borrarlo a mano |
| PDF con compresión completa (object streams) | **Pierde datos**: se copian 0 páginas de ese PDF y el original se borra igual |

## Release y demo
- Release `v1.0.0` (publicado el 10/12/2026). El anterior, `v0.1.0-alpha` (2022), queda como está.
- Release `v1.0.1`: cambia el ícono por uno propio (ver "Ícono"). Se crea como borrador después de mergear el PR del ícono y lo publica el dueño del repo; el `.zip` es `UnirPdfsDrive-v1.0.1.zip`, con la misma estructura (carpeta `UnirPdfsDrive-v1.0.1`).
- El `.zip` del Release (`UnirPdfsDrive-vX.Y.Z.zip`) tiene una carpeta `UnirPdfsDrive-vX.Y.Z` con `UnirPdfsDrive.exe`, `UnirPdfsDrive.exe.config`, `itextsharp.dll`, `BouncyCastle.Cryptography.dll`, `LICENSE`, `THIRD-PARTY-NOTICES.txt` y `LEEME.txt` (sin `.pdb` ni `.xml`). Desde el 13/12/2026 se arma con `.\publicacion\publicar.ps1` después de compilar en Release: toma la versión de `AssemblyInfo.cs`, comprueba que el `.exe` tenga la misma, pone la versión en el `LEEME.txt` (`publicacion/LEEME.txt`, con `{VERSION}`) y deja `artifacts\UnirPdfsDrive-vX.Y.Z.zip` (ignorado por git). Usa `ZipArchive` con rutas `/`: los `.zip` hasta v1.0.1 se armaron con `Compress-Archive` de PowerShell 5.1, que guarda las rutas con `\`.
- **El próximo Release tiene que ser v1.0.2 o v1.1.0**, subiendo `AssemblyVersion` en el PR que lo prepara: el `.exe` compilado de `master` desde el 13/12/2026 (aviso y `--acerca`) dice 1.0.1, igual que el Release v1.0.1 publicado, que no tiene esos cambios. No volver a publicar un `.zip` como v1.0.1.
- **Para cada Release nuevo:** subir `AssemblyVersion` en `AssemblyInfo.cs` en el PR que lo prepara (si no, la app avisaría de su propia versión), cambiar el nombre del `.zip` en el README y publicar el Release con etiqueta `vX.Y.Z` (sin `-beta` ni otros sufijos, que el aviso ignora).
- Antes de subirlo, probarlo descomprimido en una carpeta de prueba con la `G:` falsa de `subst` (ver "A mano").
- `docs/demo.gif` se generó desde la salida real de esa prueba (3 PDF "Comprobante-ejemplo" en `G:\Mi unidad\Facturas`, el `.exe` en `G:\UnirPdfsDrive`), dibujada como una terminal con Pillow (Python). Muestra solo la `G:` de prueba: si se rehace, revisar cada cuadro (sin rutas reales, usuario ni datos personales).
- El README enlaza `releases/latest/download/UnirPdfsDrive-v1.0.1.zip` (hasta que se publique v1.0.1 ese enlace no anda): si cambia la versión, cambiar el nombre del `.zip` en el README.
- Versión sin IA: la rama `codigo-sin-ia-legacy` (commit 500a060, 13/02/2022, etiqueta `v0.1.0`) tiene el código original. **No se toca.** Su Release es `sin-ia` ("Versión original (sin IA)", `--latest=false`), con `UnirPdfsDrive-sin-ia.zip` y `demo-sin-ia.gif`. Se compila en una copia temporal de la rama (nunca en la rama): en la copia, `AssemblyTitle` y `AssemblyProduct` de `Properties/AssemblyInfo.cs` pasan a "UnirPdfsDrive (sin IA)", y después `msbuild <la .sln de esa rama> -p:Configuration=Release -p:AssemblyName=UnirPdfsDrive-sin-ia -p:ApplicationIcon=<ruta absoluta a UnirPdfsDrive\icono.ico de master> -p:SignAssembly=false -p:SignManifests=false -p:GenerateManifests=false -p:DebugType=none -p:RootNamespace=UnirPdfsDriveSinIa` (antes, `-t:restore -p:RestorePackagesConfig=true`). El resto del código queda igual. Verificar que el nombre viejo del proyecto no aparezca en `(Get-Item UnirPdfsDrive-sin-ia.exe).VersionInfo`, ni en el `.exe` ni en el `.exe.config`. Ese código no muestra mensajes y tiene la salida fija en `G:\Mi unidad\Facturas`; se prueba igual, con la `G:` falsa de `subst`.
- `docs/demo-sin-ia.gif` se dibujó igual que `demo.gif` (terminal con Pillow), con la salida real de esa prueba. No puede mostrar el nombre viejo del proyecto ni datos personales: si se rehace, revisar cada cuadro.
- No hace falta modo demo: la app solo usa las carpetas que se le configuran, y la demo se hace con una unidad y PDF de prueba.

## Aviso de versión nueva
- Agregado el 13/12/2026, siguiendo `Actualizaciones.cs` de Quita-nodos-3000 (PR 6), adaptado a .NET Framework 4.7.2 y C# 7.3 sin dependencias nuevas: `HttpClient` (`System.Net.Http`) y `JavaScriptSerializer` (`System.Web.Extensions`, parte de .NET Framework).
- Consulta `https://api.github.com/repos/Gurizzo/Unir-PDFs-Drive/releases/latest` con `Accept` y `User-Agent: UnirPdfsDrive` (sin versión ni datos), 5 s de tiempo máximo y 256 KB de tope. Sin cookies y sin seguir redirecciones (`AllowAutoRedirect = false`: una redirección cuenta como error).
- Ignora borradores, versiones previas y etiquetas que no son `v?N.N[.N[.N]]` (el Release `sin-ia` no cuenta). El enlace se arma con la etiqueta validada; nunca usa el `html_url` de la respuesta.
- Una vez por día: anota la fecha (`yyyy-MM-dd`) en `%LOCALAPPDATA%\UnirPdfsDrive\ultima-consulta-de-version.txt` **antes** de consultar; si no se puede guardar, no consulta.
- TLS: una app para 4.7.2 usa `SystemDefault` (lo que elija Windows: TLS 1.2/1.3 en Windows 10/11). Si alguien fijó una lista vieja, `AsegurarTls12` le suma TLS 1.2.
- Corre en segundo plano mientras se unen los PDF; al final `Main` espera como mucho 6 s y muestra `Hay una versión nueva (vX.Y.Z): <enlace>`. Nunca lanza ni muestra errores.
- Prueba a mano (13/12/2026, PC, Windows 11): copia compilada con `AssemblyVersion("1.0.0")` contra GitHub real → avisa de v1.0.1; versión 1.0.1 → no avisa; segunda corrida el mismo día → no consulta; sin conexión (proxy `127.0.0.1:9` en `<system.net><defaultProxy>` del `.exe.config`) → une igual, sin aviso ni error; red que no contesta (proxy local que acepta y se calla) → 5,1 s y sigue; `AvisarVersionNueva=false` → no consulta ni crea el archivo; `--acerca`, `--ayuda`, `/?` y opción desconocida (código 2, no une). También el `.zip` armado con `publicar.ps1`, descomprimido.

## Ícono
- Diseño **propio** (10/12/2026), dibujado a mano en `assets/icono.svg`: tres hojas apiladas y una flecha roja que junta dos caminos en uno ("varios PDF → uno"). No usa recursos de terceros.
- Reemplazó al ícono viejo (una "Z" blanca sobre azul, de 2021, sin fuente), que parecía el logo de una empresa. El Release v1.0.0 todavía lo tiene; desde v1.0.1 va el nuevo.
- Para regenerar el `.ico` después de tocar el SVG: `python assets/generar-icono.py` (necesita Chrome o Edge para dibujar el SVG y `ffmpeg` en el PATH; el `.ico` se arma con la biblioteca estándar de Python). 16, 32 y 48 px van como BMP de 32 bits y 256 px como PNG.

## Decisiones
- El 10/12/2026 el repo pasó a llamarse Unir-PDFs-Drive: solución `Unir-PDFs-Drive.sln`, proyecto y ejecutable `UnirPdfsDrive` (`RootNamespace` `UnirPdfsDrive`). El namespace del código sigue siendo `MergePDF` para no renombrar código existente.
- Entrada y salida se configuran en `App.config` (`DirectorioDeCreacion`, `DirectorioDeSalida`). El valor por defecto sigue siendo la carpeta de `G:` de siempre, para no cambiar el comportamiento de quien ya la usa.
- Ya no se crea `Respaldo.pdf`: el PDF del mes se escribe en un `.tmp` y se reemplaza solo cuando está completo. Si aparece un `Respaldo.pdf` viejo en la entrada se saltea y se avisa, para no duplicar páginas.
- Licencia **AGPL-3.0** (elegida por el dueño el 10/12/2026): la app usa iTextSharp 5 (AGPL) y el `.zip` del Release lo redistribuye; la app no se vende (práctica, portfolio y uso personal). BouncyCastle.Cryptography es MIT. El `LICENSE` va también dentro del `.zip`.
- Un archivo salteado (no PDF, dañado o protegido) no frena la corrida: se unen los válidos y el salteado queda en la carpeta. Un error durante la unión sí frena todo y no borra nada.
- "Acerca de" (13/12/2026) como opción `--acerca` porque es una app de consola; cumple también los "avisos legales apropiados" que pide la AGPL. Si cambian las librerías o sus versiones, actualizar a la vez `AcercaDe.cs`, `THIRD-PARTY-NOTICES.txt`, `publicacion/LEEME.txt` y el README.
- La app no usa ninguna librería de Google: trabaja con una carpeta común, que puede estar sincronizada con Google Drive para escritorio.

## Pendientes
- iTextSharp 5 está discontinuado (AGPL). BouncyCastle ya está en 2.7.0, sin avisos NU1902. A largo plazo, evaluar migrar a otra librería.
- Sumar la app al portfolio cuando el Release v1.0.0 esté publicado.
