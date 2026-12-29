using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// Il parco e il suo cantiere (T35), con le forme di <see cref="ParcoSullaMappa"/>: nel terzo in fondo del lotto,
    /// a sinistra visto dal davanti. Forme semplici fatte dal codice, senza collider: i clic vanno alle persone e al
    /// blocco sotto. Si creano la prima volta che servono. La vista Qualita' colora i blocchi per qualita'.
    /// [inventata per il gioco]
    /// </summary>
    public sealed partial class Mappa
    {
        private sealed class Parco
        {
            public GameObject Pronto, Cantiere;
        }

        private readonly Dictionary<int, Parco> _parchi = new Dictionary<int, Parco>();
        private Material _materialeParchi;

        /// <summary>Il punto sopra il centro del parco, nel mondo: per il cartellino del cantiere e il segno della voce.</summary>
        /// <param name="lotto">Parte 4: il lotto del parco (0 a sinistra, 1 a destra).</param>
        public static Vector3 CentroParco(int isolato, float sopra = 0f, int lotto = 0) =>
            CentroIsolato(isolato) + new Vector3(ParcoSullaMappa.CentroX + EdificiSullaMappa.SpostamentoLotto(EdificiSullaMappa.MetaDi(lotto)), AltezzaBlocco + sopra,
                ParcoSullaMappa.CentroZ);

        // Il cartellino del cantiere si aggancia al bordo in fondo del lotto: guardando dal davanti sta sopra quel punto,
        // guardando dal fondo sotto. Cosi' resta dalla parte opposta alle persone in tutte e 4 le viste (PostoCartellino).

        private void AggiornaParchi()
        {
            if (_partita == null) return;
            foreach (Isolato isolato in _partita.Quartiere.Isolati)
            {
                StatoParco stato = isolato.Parco(_partita.SettimanaInCorso);
                if (stato == StatoParco.Nessuno && !_parchi.ContainsKey(isolato.Id)) continue;
                if (!_parchi.TryGetValue(isolato.Id, out Parco parco))
                {
                    parco = new Parco
                    {
                        Pronto = CreaParco(isolato.Id, "pronto", ParcoSullaMappa.Pronto),
                        Cantiere = CreaParco(isolato.Id, "cantiere", ParcoSullaMappa.Cantiere)
                    };
                    _parchi[isolato.Id] = parco;
                    // Paese di legno: il lotto -1 e' quello che danno i collider del parco.
                    RegistraLegno(parco.Pronto, isolato.Id, -1, "parco pronto", _ => EdificiDiLegno.DelParco(ParcoSullaMappa.Pronto), _ => true);
                    RegistraLegno(parco.Cantiere, isolato.Id, -1, "parco cantiere", _ => EdificiDiLegno.DelParco(ParcoSullaMappa.Cantiere), _ => true);
                }

                Attiva(parco.Pronto, stato == StatoParco.Pronto);
                Attiva(parco.Cantiere, stato == StatoParco.Cantiere);
                // Parte 4: nel suo lotto. Fermento 1.0: nella sua casella, largo la meta' se e' piccolo.
                bool piccolo = EdificiSullaMappa.Caselle > 2 && isolato.ParcoPiccolo(_partita.SettimanaInCorso);
                float scala = piccolo ? EdificiSullaMappa.ScalaPiccolo : 1f;
                float centro = EdificiSullaMappa.CentroDi(isolato.LottoParco, piccolo ? 1 : _partita.LarghezzaIntero);
                Vector3 posto = CentroIsolato(isolato.Id) + Vector3.up * AltezzaBlocco
                                + Vector3.right * (centro - EdificiSullaMappa.CentroLotto(0) * scala);
                parco.Pronto.transform.localPosition = posto;
                parco.Cantiere.transform.localPosition = posto;
                // Parte 1: nella vista Legami i parchi si abbassano, per non coprire le linee.
                var alto = new Vector3(scala, Vista == Vista.Legami ? AltezzaNeiLegami : 1f, 1f);
                parco.Pronto.transform.localScale = alto;
                parco.Cantiere.transform.localScale = alto;
            }
        }

        private static void Attiva(GameObject oggetto, bool attivo)
        {
            if (oggetto.activeSelf != attivo) oggetto.SetActive(attivo);
        }

        private GameObject CreaParco(int isolato, string nome, ParcoSullaMappa.Pezzo[] pezzi)
        {
            var radice = new GameObject($"Isolato {isolato}: parco {nome}").transform;
            radice.SetParent(transform, false);
            radice.localPosition = CentroIsolato(isolato) + Vector3.up * AltezzaBlocco;
            foreach (ParcoSullaMappa.Pezzo pezzo in pezzi)
            {
                PrimitiveType tipo = !pezzo.Tondo ? PrimitiveType.Cube
                    : pezzo.Forma == ParcoSullaMappa.Forma.Chioma ? PrimitiveType.Sphere : PrimitiveType.Cylinder;
                // Parte 4: il parco prende il clic per il suo lotto.
                Renderer r = Crea(tipo, pezzo.Forma.ToString(), _materialeParchi, radice, true);
                Collider c = r.GetComponent<Collider>();
                _sottoIlClic[c] = (false, isolato);
                _lottoDi[c] = (isolato, -1);
                float alto = pezzo.Cima - pezzo.Base;
                r.transform.localPosition = new Vector3(pezzo.X, (pezzo.Base + pezzo.Cima) / 2f, pezzo.Z);
                // Il cilindro di Unity e' alto 2.
                r.transform.localScale = new Vector3(pezzo.Largo, tipo == PrimitiveType.Cylinder ? alto / 2f : alto, pezzo.Profondo);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Colora(r, Esadecimale(ParcoSullaMappa.Colore(pezzo.Forma)));
            }

            radice.gameObject.SetActive(false);
            return radice.gameObject;
        }

        private static Color Esadecimale(int rgb) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
    }
}
