using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace MergePDF
{
    /// <summary>Versión nueva publicada en GitHub: su etiqueta (por ejemplo "v1.0.2") y la página del Release.</summary>
    public sealed class AvisoDeVersion
    {
        public AvisoDeVersion(string etiqueta, string pagina)
        {
            Etiqueta = etiqueta;
            Pagina = pagina;
        }

        public string Etiqueta { get; }
        public string Pagina { get; }
    }

    /// <summary>
    /// Aviso de versión nueva: consulta el último Release público de GitHub, como mucho una vez por día.
    /// No manda datos, no descarga ni instala nada y, si algo falla, se queda callado.
    /// </summary>
    public static class Actualizaciones
    {
        public const string UrlUltimaVersion = "https://api.github.com/repos/Gurizzo/Unir-PDFs-Drive/releases/latest";
        private const string PrefijoDePagina = "https://github.com/Gurizzo/Unir-PDFs-Drive/releases/tag/";

        /// <summary>La respuesta real pesa unos pocos KB: algo más grande que esto se descarta.</summary>
        public const int TamanioMaximoBytes = 256 * 1024;
        public static readonly TimeSpan EsperaMaxima = TimeSpan.FromSeconds(5);

        private const string FormatoDeFecha = "yyyy-MM-dd";

        // Solo números separados por puntos: "sin-ia" no es una versión y "v1.1.0-beta" es una versión previa.
        private static readonly Regex FormatoDeVersion = new Regex(@"\A[vV]?([0-9]{1,9}(?:\.[0-9]{1,9}){1,3})\z");

        /// <summary>Dónde se anota la fecha de la última consulta (por usuario de Windows).</summary>
        public static string ArchivoEstadoPorDefecto => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UnirPdfsDrive", "ultima-consulta-de-version.txt");

        /// <summary>Convierte "v1.10" en 1.10.0.0. Null si la etiqueta no es de una versión final.</summary>
        public static Version LeerVersion(string etiqueta)
        {
            Match coincidencia = FormatoDeVersion.Match(etiqueta ?? "");
            return coincidencia.Success ? Completar(Version.Parse(coincidencia.Groups[1].Value)) : null;
        }

        /// <summary>Para <see cref="Version"/>, 1.2 es menor que 1.2.0: se completan con ceros las partes que faltan.</summary>
        private static Version Completar(Version version) =>
            new Version(version.Major, version.Minor, Math.Max(version.Build, 0), Math.Max(version.Revision, 0));

        /// <summary>
        /// Lee la respuesta de la API. Null si no es un Release final con etiqueta de versión.
        /// El enlace se arma con la etiqueta ya validada, sin usar el que viene en la respuesta:
        /// así solo puede ser un Release de este repo.
        /// </summary>
        public static AvisoDeVersion LeerRespuesta(string json)
        {
            if (string.IsNullOrEmpty(json) || json.Length > TamanioMaximoBytes) return null;
            try
            {
                var serializador = new JavaScriptSerializer { MaxJsonLength = TamanioMaximoBytes, RecursionLimit = 32 };
                var raiz = serializador.DeserializeObject(json) as Dictionary<string, object>;
                if (raiz == null) return null;
                if (!EsFalso(raiz, "draft") || !EsFalso(raiz, "prerelease")) return null;
                object campo;
                if (!raiz.TryGetValue("tag_name", out campo)) return null;
                string etiqueta = campo as string;
                return LeerVersion(etiqueta) == null ? null : new AvisoDeVersion(etiqueta, PrefijoDePagina + etiqueta);
            }
            catch (Exception)
            {
                return null; // JSON inválido, demasiado anidado o con tipos raros
            }
        }

        private static bool EsFalso(Dictionary<string, object> raiz, string nombre)
        {
            object campo;
            return raiz.TryGetValue(nombre, out campo) && campo is bool && !(bool)campo;
        }

        /// <summary>Se avisa solo si la publicada es una versión final mayor que la instalada.</summary>
        public static bool HayQueAvisar(string publicada, Version instalada)
        {
            Version nueva = LeerVersion(publicada);
            return nueva != null && instalada != null && nueva > Completar(instalada);
        }

        /// <summary>
        /// Devuelve el aviso a mostrar, o null si hoy ya se consultó, no hay nada nuevo o algo falló. Nunca lanza.
        /// </summary>
        public static async Task<AvisoDeVersion> BuscarAsync(
            Version instalada, DateTime hoy, string archivoEstado, Func<Task<string>> consultar)
        {
            try
            {
                if (LeerUltimaConsulta(archivoEstado) == hoy.Date) return null;

                // La fecha se anota antes de consultar: si no se puede guardar, no se consulta,
                // y así nunca hay más de una consulta por día.
                Directory.CreateDirectory(Path.GetDirectoryName(archivoEstado));
                File.WriteAllText(archivoEstado, hoy.ToString(FormatoDeFecha, CultureInfo.InvariantCulture));

                AvisoDeVersion aviso = LeerRespuesta(await consultar().ConfigureAwait(false));
                return aviso != null && HayQueAvisar(aviso.Etiqueta, instalada) ? aviso : null;
            }
            catch
            {
                return null; // el aviso es opcional: nunca molesta ni corta la app
            }
        }

        /// <summary>Pide el último Release, sin claves ni datos. Null si no hay conexión, tarda, falla o pesa demasiado.</summary>
        public static async Task<string> ConsultarAsync(HttpMessageHandler manejador = null, TimeSpan? espera = null)
        {
            try
            {
                AsegurarTls12();
                using (var cliente = new HttpClient(manejador ?? CrearManejador()))
                {
                    cliente.Timeout = espera ?? EsperaMaxima;
                    cliente.MaxResponseContentBufferSize = TamanioMaximoBytes;
                    cliente.DefaultRequestHeaders.Add("Accept", "application/vnd.github+json");
                    cliente.DefaultRequestHeaders.Add("User-Agent", "UnirPdfsDrive"); // GitHub lo exige; va sin versión ni datos de la PC
                    return await cliente.GetStringAsync(UrlUltimaVersion).ConfigureAwait(false);
                }
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Sin cookies y sin seguir redirecciones: la API contesta directo, así que una redirección
        /// cuenta como error y no se muestra nada.
        /// </summary>
        public static HttpClientHandler CrearManejador() =>
            new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false };

        /// <summary>
        /// Una app para .NET Framework 4.7 o más usa los protocolos que elige Windows (SystemDefault), que en
        /// Windows 10/11 incluyen TLS 1.2 y 1.3. Si alguien fijó una lista vieja (por ejemplo con el registro),
        /// se le suma TLS 1.2, que es lo mínimo que acepta GitHub.
        /// </summary>
        public static void AsegurarTls12()
        {
            SecurityProtocolType actual = ServicePointManager.SecurityProtocol;
            if (actual != SecurityProtocolType.SystemDefault && (actual & SecurityProtocolType.Tls12) == 0)
                ServicePointManager.SecurityProtocol = actual | SecurityProtocolType.Tls12;
        }

        private static DateTime? LeerUltimaConsulta(string ruta)
        {
            if (!File.Exists(ruta)) return null;
            DateTime fecha;
            // Un archivo dañado se toma como si no hubiera consulta previa.
            return DateTime.TryParseExact(File.ReadAllText(ruta).Trim(), FormatoDeFecha, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out fecha) ? fecha : (DateTime?)null;
        }
    }
}
