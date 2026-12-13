using MergePDF;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace UnirPdfsDrive.Pruebas
{
    [TestClass]
    public class PruebasActualizaciones
    {
        private static readonly Version Instalada = new Version(1, 0, 1, 0); // como la da el ensamblado
        private static readonly DateTime Hoy = new DateTime(2026, 12, 13);
        private const string PaginaEsperada = "https://github.com/Gurizzo/Unir-PDFs-Drive/releases/tag/v1.0.2";

        private string _carpeta;

        [TestInitialize]
        public void Preparar()
        {
            _carpeta = Path.Combine(Path.GetTempPath(), "unir-pdfs-actualizaciones-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_carpeta);
        }

        [TestCleanup]
        public void Limpiar()
        {
            if (Directory.Exists(_carpeta))
                Directory.Delete(_carpeta, true);
        }

        private static string Respuesta(string etiqueta, string pagina = "https://github.com/Gurizzo/Unir-PDFs-Drive/releases/tag/x",
            string borrador = "false", string previa = "false") =>
            "{\"html_url\":\"" + pagina + "\",\"id\":1,\"tag_name\":\"" + etiqueta + "\",\"draft\":" + borrador +
            ",\"prerelease\":" + previa + ",\"body\":\"Notas\",\"assets\":[{\"name\":\"a.zip\",\"uploader\":{\"login\":\"x\"}}]}";

        private static Func<Task<string>> Contesta(string texto) => () => Task.FromResult(texto);

        [DataTestMethod]
        [DataRow("1.10", "1.9", 1)]
        [DataRow("v1.10.0", "1.9.9", 1)]
        [DataRow("v1.0.2", "1.0.1.0", 1)]
        [DataRow("2.0.0", "1.99.99", 1)]
        [DataRow("1.0.1", "1.0", 1)]
        [DataRow("1.9", "1.10", -1)]
        [DataRow("V1.0.1", "1.0.1.0", 0)]
        public void ComparaPorNumero(string a, string b, int esperado) =>
            Assert.AreEqual(esperado, Math.Sign(Actualizaciones.LeerVersion(a).CompareTo(Actualizaciones.LeerVersion(b))));

        [DataTestMethod]
        [DataRow("sin-ia")]
        [DataRow("v1.1.0-beta")]
        [DataRow("v0.1.0-alpha")]
        [DataRow("v")]
        [DataRow("2022")]
        [DataRow("1.0.2\n")]
        [DataRow(" 1.0.2")]
        [DataRow("1.0.2/../../otro")]
        [DataRow("1..0")]
        [DataRow("1.2.3.4.5")]
        [DataRow("99999999999.0")]
        [DataRow("\u0661.\u0662")] // dígitos arábigos
        [DataRow("")]
        [DataRow(null)]
        public void IgnoraEtiquetasQueNoSonDeUnaVersionFinal(string etiqueta) =>
            Assert.IsNull(Actualizaciones.LeerVersion(etiqueta));

        [TestMethod]
        public void AvisaSoloDeVersionesMayores()
        {
            Assert.IsTrue(Actualizaciones.HayQueAvisar("v1.0.2", Instalada));
            Assert.IsTrue(Actualizaciones.HayQueAvisar("v1.10.0", new Version(1, 9)));
            Assert.IsFalse(Actualizaciones.HayQueAvisar("v1.0.1", Instalada));
            Assert.IsFalse(Actualizaciones.HayQueAvisar("v1.0.1", new Version(1, 0, 1)));
            Assert.IsFalse(Actualizaciones.HayQueAvisar("v1.0.0", Instalada));
            Assert.IsFalse(Actualizaciones.HayQueAvisar("v0.1.0", Instalada));
            Assert.IsFalse(Actualizaciones.HayQueAvisar("sin-ia", Instalada));
            Assert.IsFalse(Actualizaciones.HayQueAvisar("v1.0.2", null));
        }

        [TestMethod]
        public void LeeElReleaseEIgnoraBorradoresVersionesPreviasYSinIa()
        {
            AvisoDeVersion aviso = Actualizaciones.LeerRespuesta(Respuesta("v1.0.2"));
            Assert.AreEqual("v1.0.2", aviso.Etiqueta);
            Assert.AreEqual(PaginaEsperada, aviso.Pagina);
            Assert.IsNull(Actualizaciones.LeerRespuesta(Respuesta("v1.0.2", borrador: "true")));
            Assert.IsNull(Actualizaciones.LeerRespuesta(Respuesta("v1.0.2", previa: "true")));
            Assert.IsNull(Actualizaciones.LeerRespuesta(Respuesta("sin-ia")));
        }

        [DataTestMethod]
        [DataRow("https://github.com/OtroUsuario/Unir-PDFs-Drive/releases/tag/v1.0.2")]
        [DataRow("https://github.com.ejemplo.com/Gurizzo/Unir-PDFs-Drive/releases/tag/v1.0.2")]
        [DataRow("https://github.com/Gurizzo/Unir-PDFs-Drive/releases/../../../otro")]
        [DataRow("file:///C:/Windows/System32/calc.exe")]
        public void UnEnlaceAjenoNuncaSeUsa(string pagina) =>
            Assert.AreEqual(PaginaEsperada, Actualizaciones.LeerRespuesta(Respuesta("v1.0.2", pagina)).Pagina);

        [DataTestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("<html>portal del wifi</html>")]
        [DataRow("[]")]
        [DataRow("null")]
        [DataRow("{\"message\":\"Not Found\"}")]
        [DataRow("{\"tag_name\":\"v1.0.2\"}")]
        [DataRow("{\"tag_name\":102,\"draft\":false,\"prerelease\":false}")]
        [DataRow("{\"tag_name\":\"v1.0.2\",\"draft\":\"false\",\"prerelease\":false}")]
        [DataRow("{\"tag_name\":\"\\ud800\",\"draft\":false,\"prerelease\":false}")]
        [DataRow("{\"tag_name\":\"v1.0.2\",\"draft\":false")]
        public void UnaRespuestaInvalidaNoAvisa(string json) => Assert.IsNull(Actualizaciones.LeerRespuesta(json));

        [TestMethod]
        public void UnaRespuestaMuyAnidadaOEnormeNoAvisa()
        {
            string anidada = new string('[', 5000) + new string(']', 5000);
            Assert.IsNull(Actualizaciones.LeerRespuesta(anidada));
            string enorme = Respuesta("v1.0.2").Replace("Notas", new string('a', Actualizaciones.TamanioMaximoBytes));
            Assert.IsNull(Actualizaciones.LeerRespuesta(enorme));
        }

        [TestMethod]
        public async Task ConsultaUnaSolaVezPorDiaAunqueFalle()
        {
            string archivo = Path.Combine(_carpeta, "nueva", "ultima-consulta.txt");
            int consultas = 0;
            Func<DateTime, string, Task<AvisoDeVersion>> buscar = (dia, texto) => Actualizaciones.BuscarAsync(Instalada, dia, archivo,
                () => { consultas++; return Task.FromResult(texto); });

            Assert.IsNull(await buscar(Hoy, null)); // sin conexión
            Assert.IsNull(await buscar(Hoy.AddHours(20), Respuesta("v1.0.2"))); // mismo día, más tarde
            Assert.AreEqual(1, consultas);

            Assert.AreEqual("v1.0.2", (await buscar(Hoy.AddDays(1), Respuesta("v1.0.2")))?.Etiqueta);
            Assert.AreEqual(2, consultas);
            // Si el reloj estaba adelantado y se corrigió, se vuelve a consultar.
            await buscar(Hoy.AddDays(-3), null);
            Assert.AreEqual(3, consultas);
        }

        [TestMethod]
        public async Task LaMismaVersionOUnaVieja_NoAvisa()
        {
            string archivo = Path.Combine(_carpeta, "ultima-consulta.txt");
            Assert.IsNull(await Actualizaciones.BuscarAsync(Instalada, Hoy, archivo, Contesta(Respuesta("v1.0.1"))));
            Assert.IsNull(await Actualizaciones.BuscarAsync(Instalada, Hoy.AddDays(1), archivo, Contesta(Respuesta("v1.0.0"))));
            Assert.IsNull(await Actualizaciones.BuscarAsync(Instalada, Hoy.AddDays(2), archivo, Contesta(Respuesta("sin-ia"))));
        }

        [TestMethod]
        public async Task UnEstadoDaniadoOImposibleDeGuardarNoRompeNada()
        {
            string archivo = Path.Combine(_carpeta, "ultima-consulta.txt");
            File.WriteAllText(archivo, "esto no es una fecha");
            Assert.IsNotNull(await Actualizaciones.BuscarAsync(Instalada, Hoy, archivo, Contesta(Respuesta("v1.0.2"))));

            // Si no se puede anotar la fecha, no se consulta (si no, consultaría en cada corrida).
            bool consulto = false;
            string imposible = Path.Combine(archivo, "ultima-consulta.txt"); // la «carpeta» es un archivo
            Assert.IsNull(await Actualizaciones.BuscarAsync(Instalada, Hoy, imposible,
                () => { consulto = true; return Task.FromResult(Respuesta("v1.0.2")); }));
            Assert.IsFalse(consulto);

            Assert.IsNull(await Actualizaciones.BuscarAsync(Instalada, Hoy.AddDays(1), archivo, () => { throw new InvalidOperationException(); }));
        }

        [TestMethod]
        public async Task ConsultaLaDireccionFijaSinMandarDatos()
        {
            HttpRequestMessage pedido = null;
            string texto = await Actualizaciones.ConsultarAsync(new ManejadorFalso((p, c) =>
            {
                pedido = p;
                return Task.FromResult(new HttpResponseMessage { Content = new StringContent("{}") });
            }));
            Assert.AreEqual("{}", texto);
            Assert.AreEqual(HttpMethod.Get, pedido.Method);
            Assert.AreEqual(Actualizaciones.UrlUltimaVersion, pedido.RequestUri.ToString());
            Assert.IsNull(pedido.Content);
            CollectionAssert.AreEquivalent(new[] { "Accept", "User-Agent" }, pedido.Headers.Select(h => h.Key).ToArray());
            Assert.AreEqual("UnirPdfsDrive", pedido.Headers.UserAgent.ToString());
        }

        [TestMethod]
        public async Task UnaRespuestaEnormeSeDescartaSinLeerlaEntera()
        {
            var infinita = new FlujoInfinito();
            Assert.IsNull(await Actualizaciones.ConsultarAsync(new ManejadorFalso((p, c) =>
                Task.FromResult(new HttpResponseMessage { Content = new StreamContent(infinita) }))));
            Assert.IsTrue(infinita.Entregados < 4L * Actualizaciones.TamanioMaximoBytes, "Leyó " + infinita.Entregados + " bytes");
        }

        [TestMethod]
        public async Task SinConexionConErrorOLentaDevuelveNull()
        {
            Assert.IsNull(await Actualizaciones.ConsultarAsync(new ManejadorFalso((p, c) => { throw new HttpRequestException("sin red"); })));
            Assert.IsNull(await Actualizaciones.ConsultarAsync(new ManejadorFalso((p, c) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = new StringContent("{}") }))));
            Assert.IsNull(await Actualizaciones.ConsultarAsync(new ManejadorFalso(async (p, cancelar) =>
            {
                await Task.Delay(Timeout.Infinite, cancelar);
                return new HttpResponseMessage();
            }), TimeSpan.FromMilliseconds(100)));
        }

        [TestMethod]
        public void ElManejadorNoSigueRedireccionesNiGuardaCookies()
        {
            using (HttpClientHandler manejador = Actualizaciones.CrearManejador())
            {
                Assert.IsFalse(manejador.AllowAutoRedirect);
                Assert.IsFalse(manejador.UseCookies);
            }
        }

        [DataTestMethod]
        [DataRow(HttpStatusCode.Found)]
        [DataRow(HttpStatusCode.MovedPermanently)]
        [DataRow(HttpStatusCode.TemporaryRedirect)]
        public async Task UnaRedireccionCuentaComoError(HttpStatusCode codigo)
        {
            var respuesta = new HttpResponseMessage(codigo) { Content = new StringContent(Respuesta("v1.0.2")) };
            respuesta.Headers.Location = new Uri("https://ejemplo.com/otro");
            Assert.IsNull(await Actualizaciones.ConsultarAsync(new ManejadorFalso((p, c) => Task.FromResult(respuesta))));
        }

        [TestMethod]
        public void SinConexionDeVerdad_DevuelveNullRapido()
        {
            // Un proxy local que no existe: la conexión se rechaza enseguida, como sin red.
            var manejador = new HttpClientHandler { Proxy = new WebProxy("http://127.0.0.1:9"), UseProxy = true, UseCookies = false };
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            Assert.IsNull(Actualizaciones.ConsultarAsync(manejador).Result);
            Assert.IsTrue(reloj.Elapsed < Actualizaciones.EsperaMaxima + TimeSpan.FromSeconds(2), "Tardó " + reloj.Elapsed);
        }

        [TestMethod]
        public void SumaTls12SoloSiHayUnaListaFijaSinEl()
        {
            SecurityProtocolType antes = ServicePointManager.SecurityProtocol;
            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.SystemDefault;
                Actualizaciones.AsegurarTls12();
                Assert.AreEqual(SecurityProtocolType.SystemDefault, ServicePointManager.SecurityProtocol);

#pragma warning disable CS0618 // Tls/Tls11 están obsoletos: justamente se prueba el caso viejo
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls | SecurityProtocolType.Tls11;
#pragma warning restore CS0618
                Actualizaciones.AsegurarTls12();
                Assert.IsTrue((ServicePointManager.SecurityProtocol & SecurityProtocolType.Tls12) != 0);
            }
            finally
            {
                ServicePointManager.SecurityProtocol = antes;
            }
        }

        private sealed class ManejadorFalso : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _contestar;
            public ManejadorFalso(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> contestar) => _contestar = contestar;
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken cancelar) =>
                _contestar(pedido, cancelar);
        }

        private sealed class FlujoInfinito : Stream
        {
            public long Entregados { get; private set; }
            public override int Read(byte[] buffer, int offset, int count)
            {
                for (int i = offset; i < offset + count; i++) buffer[i] = (byte)'a';
                Entregados += count;
                return count;
            }
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }
    }
}
