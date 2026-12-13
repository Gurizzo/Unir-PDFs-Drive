using MergePDF;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace UnirPdfsDrive.Pruebas
{
    [TestClass]
    public class PruebasAcercaDe
    {
        [TestMethod]
        public void LaVersionSaleDelEnsambladoYNoEsLaVieja()
        {
            // Con 1.0.0.0 (lo que decía AssemblyInfo antes) la app avisaría siempre de v1.0.1.
            Assert.IsTrue(AcercaDe.VersionInstalada >= new Version(1, 0, 1), "Versión: " + AcercaDe.VersionInstalada);
            StringAssert.Contains(AcercaDe.Texto, "v" + AcercaDe.VersionCorta(AcercaDe.VersionInstalada));
            StringAssert.Contains(AcercaDe.LineaDeInicio, "v" + AcercaDe.VersionCorta(AcercaDe.VersionInstalada));
        }

        [TestMethod]
        public void VersionCortaSacaLaRevisionCero()
        {
            Assert.AreEqual("1.0.1", AcercaDe.VersionCorta(new Version(1, 0, 1, 0)));
            Assert.AreEqual("1.10.0", AcercaDe.VersionCorta(new Version(1, 10, 0, 0)));
            Assert.AreEqual("1.0.1.2", AcercaDe.VersionCorta(new Version(1, 0, 1, 2)));
        }

        [TestMethod]
        public void TieneAutorEnlacesYCreditos()
        {
            string texto = AcercaDe.Texto;
            StringAssert.Contains(texto, "Autor: Gurizzo");
            StringAssert.Contains(texto, "https://gurizzo.github.io/Portfolio/");
            StringAssert.Contains(texto, "https://github.com/Gurizzo/Unir-PDFs-Drive");
            StringAssert.Contains(texto, "GNU AGPL v3.0");
            StringAssert.Contains(texto, "iTextSharp 5.5.13.4");
            StringAssert.Contains(texto, "BouncyCastle.Cryptography 2.7.0");
            StringAssert.Contains(texto, "Licencia MIT");
            StringAssert.Contains(texto, "THIRD-PARTY-NOTICES.txt");
            StringAssert.Contains(texto, "AvisarVersionNueva=false");
            StringAssert.Contains(AcercaDe.Ayuda, "--acerca");
        }

        [TestMethod]
        public void NoUsaCaracteresQueLaConsolaNoMuestra()
        {
            // La consola de Windows usa la página de códigos 850: rayas largas y comillas tipográficas salen como "?".
            foreach (char c in AcercaDe.Texto + AcercaDe.Ayuda + AcercaDe.LineaDeInicio)
                Assert.IsTrue(c < 0x2000, "Carácter no soportado: U+" + ((int)c).ToString("X4"));
        }
    }
}
