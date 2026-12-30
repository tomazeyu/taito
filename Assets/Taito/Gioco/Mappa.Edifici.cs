using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// Parte 4 (T40): gli edifici sulla mappa, con le forme di <see cref="EdificiSullaMappa"/>, e i lotti cliccabili.
    /// Ogni edificio ha tre aspetti (cantiere, aperto, chiuso) creati la prima volta che servono; se ne accende uno solo.
    /// Il lampeggiante della polizia aperta si alterna con le animazioni accese, fisso con le animazioni spente.
    /// I lotti hanno una lastra sottile che prende il clic (sopra il blocco, sotto le persone); anche le forme degli
    /// edifici e del parco prendono il clic per il loro lotto. [inventata per il gioco]
    /// </summary>
    public sealed partial class Mappa
    {
        /// <summary>Il lampeggiante: mezzo giro acceso, mezzo spento.</summary>
        public const float PeriodoLampeggiante = Lampeggiante.Periodo;

        private static readonly Color RossoAcceso = new Color(0.82f, 0.23f, 0.23f), RossoSpento = new Color(0.36f, 0.12f, 0.12f);

        private readonly Dictionary<(int Edificio, EdificiSullaMappa.Stato Stato), GameObject> _edifici =
            new Dictionary<(int, EdificiSullaMappa.Stato), GameObject>();
        private readonly Dictionary<int, GameObject> _lavoriClinica = new Dictionary<int, GameObject>();
        private readonly List<Renderer> _lampeggianti = new List<Renderer>();

        /// <summary>Il lotto di un collider: -1 vuol dire il lotto del parco dell'isolato.</summary>
        private readonly Dictionary<Collider, (int Isolato, int Lotto)> _lottoDi = new Dictionary<Collider, (int, int)>();

        /// <summary>Con le animazioni spente il lampeggiante resta acceso fisso.</summary>
        public bool Animazioni { get; set; } = true;

        /// <summary>Il lotto sotto il clic (con il parco, il suo lotto di adesso). Falso se il collider non e' di un lotto.</summary>
        public bool TrovaLotto(Collider collider, out int isolato, out int lotto)
        {
            isolato = lotto = -1;
            if (_partita == null || collider == null || !_lottoDi.TryGetValue(collider, out var dove)) return false;
            isolato = dove.Isolato;
            lotto = dove.Lotto != -1 ? dove.Lotto : _partita.Quartiere.Isolati[isolato].LottoParco;
            return true;
        }

        /// <summary>Il centro della casella sopra il blocco, nel mondo: per il menu e il cartellino del cantiere.</summary>
        public static Vector3 CentroLotto(int isolato, int lotto, float sopra = 0f)
        {
            (float minX, float maxX, float minZ, float maxZ) = EdificiSullaMappa.ZonaCasella(lotto);
            return CentroIsolato(isolato) + new Vector3((minX + maxX) / 2f, AltezzaBlocco + sopra, (minZ + maxZ) / 2f);
        }

        /// <summary>Il cartellino di un cantiere nel lotto: al bordo in fondo, come quello del parco (T35).</summary>
        public static Vector3 PostoCartellino(int isolato, int lotto) =>
            CentroIsolato(isolato) + new Vector3(EdificiSullaMappa.CentroLotto(EdificiSullaMappa.MetaDi(lotto)), AltezzaBlocco,
                ParcoSullaMappa.Dietro);

        /// <summary>Le lastre dei lotti, una volta, se la partita ha i lotti.</summary>
        private void CostruisciLotti(Material materiale)
        {
            EdificiSullaMappa.Caselle = _partita.NumeroCaselle;
            if (!MenuDelLotto.ConLotti(_partita.Parametri)) return;
            int lotti = EdificiSullaMappa.CaselleDisegnate(_partita.NumeroCaselle);
            foreach (Isolato isolato in _partita.Quartiere.Isolati)
                for (int lotto = 0; lotto < lotti; lotto++)
                {
                    (float minX, float maxX, float minZ, float maxZ) = EdificiSullaMappa.ZonaCasella(lotto);
                    Renderer lastra = Crea(PrimitiveType.Cube, $"Isolato {isolato.Id}: casella {lotto + 1}", materiale, transform, true);
                    lastra.transform.localPosition = CentroIsolato(isolato.Id)
                                                     + new Vector3((minX + maxX) / 2f, AltezzaBlocco + 0.004f, (minZ + maxZ) / 2f);
                    lastra.transform.localScale = new Vector3(maxX - minX, 0.008f, maxZ - minZ);
                    lastra.enabled = false; // si vede il blocco: la lastra serve solo al clic
                    Collider c = lastra.GetComponent<Collider>();
                    _sottoIlClic[c] = (false, isolato.Id);
                    _lottoDi[c] = (isolato.Id, lotto);
                }
        }

        private void AggiornaEdifici()
        {
            if (_partita == null) return;
            int settimana = _partita.SettimanaInCorso;
            foreach (GameObject oggetto in _edifici.Values) Attiva(oggetto, false);
            foreach (GameObject oggetto in _lavoriClinica.Values) Attiva(oggetto, false);
            float altezza = Vista == Vista.Legami ? AltezzaNeiLegami : 1f;
            bool caselle = EdificiSullaMappa.Caselle > 2;

            foreach (Isolato isolato in _partita.Quartiere.Isolati)
                foreach (Edificio e in isolato.Edifici)
                {
                    EdificiSullaMappa.Stato stato = EdificiSullaMappa.StatoDi(e, settimana);
                    TipoEdificio tipo = e.Tipo(settimana);
                    // Pronta la clinica, l'aspetto cambia: la chiave tiene conto del tipo con un id diverso.
                    int chiave = tipo == TipoEdificio.Clinica ? -e.Id : e.Id;
                    if (!_edifici.TryGetValue((chiave, stato), out GameObject oggetto))
                    {
                        List<EdificiSullaMappa.Pezzo> pezzi = EdificiSullaMappa.Di(tipo, stato);
                        oggetto = CreaEdificio(isolato.Id, e.Lotto, $"{Frasi.NomeEdificio(tipo)} {stato}", pezzi);
                        _edifici[(chiave, stato)] = oggetto;
                        RegistraLegno(oggetto, isolato.Id, e.Lotto, $"{tipo} {stato}", LegnoDi(tipo, stato)); // paese di legno
                    }

                    if (stato == EdificiSullaMappa.Stato.Cantiere)
                    {
                        // T70: dalla meta' dei lavori si vede mezzo edificio.
                        bool meta = 2 * (settimana - e.CostruitoIn) >= e.ProntoDa - e.CostruitoIn;
                        AggiornaForma(oggetto, $"{tipo} {stato}{(meta ? " meta" : "")}", LegnoDi(tipo, stato, meta));
                    }

                    Attiva(oggetto, true);
                    // Fermento 1.0: il piccolo e' largo la meta', nella sua casella; ampliato prende la sua meta'.
                    bool piccolo = caselle && e.Piccolo(settimana);
                    Metti(oggetto, isolato.Id, e.Lotto, piccolo ? 1 : _partita.LarghezzaIntero, piccolo, altezza);
                    if (caselle && e.AmpliamentoInCantiere(settimana))
                    {
                        // I lavori dell'ampliamento: pali sulla meta' intera, il piccolo intanto funziona.
                        if (!_lavoriClinica.TryGetValue(-1000 - e.Id, out GameObject amplia))
                        {
                            List<EdificiSullaMappa.Pezzo> pezzi = EdificiSullaMappa.LavoriAmpliamento(tipo);
                            amplia = CreaEdificio(isolato.Id, e.Lotto, "lavori dell'ampliamento", pezzi);
                            _lavoriClinica[-1000 - e.Id] = amplia;
                            RegistraLegno(amplia, isolato.Id, e.Lotto, $"ampliamento {tipo}", _ => EdificiDiLegno.LavoriIntorno(tipo));
                        }

                        Attiva(amplia, true);
                        Metti(amplia, isolato.Id, e.Lotto, 2, false, altezza);
                    }

                    if (!e.ClinicaInCantiere(settimana)) continue;
                    if (!_lavoriClinica.TryGetValue(e.Id, out GameObject lavori))
                    {
                        List<EdificiSullaMappa.Pezzo> pezzi = EdificiSullaMappa.LavoriClinica();
                        lavori = CreaEdificio(isolato.Id, e.Lotto, "lavori della clinica", pezzi);
                        _lavoriClinica[e.Id] = lavori;
                        RegistraLegno(lavori, isolato.Id, e.Lotto, "lavori della clinica", _ => EdificiDiLegno.LavoriIntorno(TipoEdificio.Clinica));
                    }

                    Attiva(lavori, true);
                    Metti(lavori, isolato.Id, e.Lotto, _partita.LarghezzaIntero, false, altezza);
                }

            AggiornaMacerieEAttivita(altezza);
            AggiornaLegnoEdifici();
        }

        /// <summary>Mette un oggetto disegnato al centro del lotto nella sua casella, largo la meta' se e' piccolo.</summary>
        private void Metti(GameObject oggetto, int isolato, int casella, int larghezza, bool piccolo, float altezza)
        {
            oggetto.transform.localPosition = CentroIsolato(isolato)
                                              + new Vector3(EdificiSullaMappa.CentroDi(casella, larghezza), AltezzaBlocco, 0f);
            oggetto.transform.localScale = new Vector3(piccolo ? EdificiSullaMappa.ScalaPiccolo : 1f, altezza, 1f);
        }

        private GameObject CreaEdificio(int isolato, int lotto, string nome, List<EdificiSullaMappa.Pezzo> pezzi)
        {
            var radice = new GameObject($"Isolato {isolato}: {nome}").transform;
            radice.SetParent(transform, false);
            radice.localPosition = CentroIsolato(isolato)
                                   + new Vector3(EdificiSullaMappa.CentroLotto(EdificiSullaMappa.MetaDi(lotto)), AltezzaBlocco, 0f);
            foreach (EdificiSullaMappa.Pezzo pezzo in pezzi)
            {
                Renderer r = Crea(pezzo.Tondo ? PrimitiveType.Cylinder : PrimitiveType.Cube, "pezzo", _materialeParchi, radice, true);
                float alto = pezzo.Cima - pezzo.Base;
                r.transform.localPosition = new Vector3(pezzo.X, (pezzo.Base + pezzo.Cima) / 2f, pezzo.Z);
                r.transform.localScale = new Vector3(pezzo.Largo, pezzo.Tondo ? alto / 2f : alto, pezzo.Profondo);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Colora(r, Esadecimale(pezzo.Colore));
                Collider c = r.GetComponent<Collider>();
                _sottoIlClic[c] = (false, isolato);
                _lottoDi[c] = (isolato, lotto);
                if (pezzo.Lampeggiante) _lampeggianti.Add(r);
            }

            radice.gameObject.SetActive(false);
            return radice.gameObject;
        }

        /// <summary>Ogni fotogramma: il lampeggiante della polizia aperta.</summary>
        private void Lampeggia()
        {
            if (_lampeggianti.Count == 0) return;
            bool acceso = Lampeggiante.Acceso(_partita, Animazioni, Time.unscaledTime); // T50: spento se corrotto
            foreach (Renderer r in _lampeggianti)
                if (r != null && r.gameObject.activeInHierarchy)
                    Colora(r, acceso ? RossoAcceso : RossoSpento);
        }

        private void SvuotaEdifici()
        {
            _edifici.Clear();
            _lavoriClinica.Clear();
            _lampeggianti.Clear();
            SvuotaLegnoEdifici();
            _lottoDi.Clear();
            SvuotaAttivita();
            _segniLavoro.Clear();
            _lampioni.Clear();
            _bandierine.Clear();
            _incerti.Clear();
        }
    }
}
