using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// Fermento 1c: sulla persona chi lavora per una fazione porta il grembiule del suo colore (azzurro per te, arancio
    /// per il rivale), chi e' cliente la borsa; il gestore di un negozio ha sopra la testa un'insegna rosa (il nome sta
    /// nella scheda e al passaggio del mouse). Il corpo resta del colore della sua posizione: chi lavora per te senza
    /// seguirti ne' piegarsi e' bianco. Pezzi senza collider, appesi al corpo e alla testa. [inventata per il gioco]
    /// </summary>
    public sealed partial class Mappa
    {
        private const int RosaInsegna = 0xE07FA6;

        /// <summary>Fermento 2e: la fascia al braccio del collaboratore, gialla: si vede sul corpo azzurro e su quello arancio.</summary>
        private const int GialloFascia = 0xF2C230;

        private sealed class SegniDelLavoro
        {
            public Renderer Grembiule, Borsa, Insegna, PaloInsegna, Fascia;
        }

        private readonly Dictionary<int, SegniDelLavoro> _segniLavoro = new Dictionary<int, SegniDelLavoro>();

        private void AggiornaLavoro()
        {
            if (_partita == null || _materialeParchi == null) return;
            foreach (Pedina pedina in _pedine)
            {
                Abitante a = pedina.Abitante;
                bool dipendente = a.Impiego == Impiego.Dipendente;
                bool cliente = a.Impiego == Impiego.Cliente;
                bool gestore = _partita.EGestore(a);
                bool collabora = _partita.Parametri.CollaboratoriPossibili && _partita.CollaboratoreDi(a.Id) != null;
                if (!dipendente && !cliente && !gestore && !collabora && !_segniLavoro.ContainsKey(a.Id)) continue;
                if (!_segniLavoro.TryGetValue(a.Id, out SegniDelLavoro segni))
                {
                    segni = CreaSegni(pedina);
                    _segniLavoro[a.Id] = segni;
                }

                // Piu' scuro della pedina: si vede anche su chi segue (corpo dello stesso colore).
                Color colore = Color.Lerp(a.ImpiegoDi == IdFazione.Rivale ? Colori.RivaleSeguaci : Colori.TuSeguaci, Color.black, 0.5f);
                segni.Grembiule.gameObject.SetActive(dipendente);
                segni.Borsa.gameObject.SetActive(cliente);
                segni.Insegna.gameObject.SetActive(gestore);
                segni.PaloInsegna.gameObject.SetActive(gestore);
                segni.Fascia.gameObject.SetActive(collabora);
                if (dipendente) Colora(segni.Grembiule, colore);
                if (cliente) Colora(segni.Borsa, colore);
            }
        }

        private SegniDelLavoro CreaSegni(Pedina pedina)
        {
            var segni = new SegniDelLavoro
            {
                Grembiule = PezzoDelLavoro(pedina.CorpoPerno, "grembiule", new Vector3(0f, Omino.AltezzaCorpo * 0.38f, -Omino.RaggioCorpo * 0.92f),
                    new Vector3(Omino.RaggioCorpo * 1.2f, Omino.AltezzaCorpo * 0.5f, 0.03f)),
                Borsa = PezzoDelLavoro(pedina.CorpoPerno, "borsa", new Vector3(Omino.RaggioCorpo + 0.05f, Omino.AltezzaCorpo * 0.3f, 0f),
                    new Vector3(0.07f, 0.15f, 0.16f)),
                PaloInsegna = PezzoDelLavoro(pedina.TestaPerno, "palo dell'insegna", new Vector3(0f, Omino.RaggioTesta + 0.06f, 0f),
                    new Vector3(0.02f, 0.12f, 0.02f)),
                Insegna = PezzoDelLavoro(pedina.TestaPerno, "insegna", new Vector3(0f, Omino.RaggioTesta + 0.15f, 0f), new Vector3(0.26f, 0.1f, 0.03f)),
                Fascia = PezzoDelLavoro(pedina.CorpoPerno, "fascia del collaboratore", new Vector3(0f, Omino.AltezzaCorpo * 0.72f, 0f),
                    new Vector3(Omino.RaggioCorpo * 2.2f, 0.06f, Omino.RaggioCorpo * 2.2f))
            };
            Colora(segni.Fascia, Esadecimale(GialloFascia));
            Colora(segni.Insegna, Esadecimale(RosaInsegna));
            Colora(segni.PaloInsegna, Colori.Tronco);
            return segni;
        }

        private Renderer PezzoDelLavoro(Transform genitore, string nome, Vector3 posto, Vector3 misure)
        {
            Renderer r = Crea(PrimitiveType.Cube, nome, _materialeParchi, genitore, false);
            r.transform.localPosition = posto;
            r.transform.localScale = misure;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.gameObject.SetActive(false);
            return r;
        }
    }
}
