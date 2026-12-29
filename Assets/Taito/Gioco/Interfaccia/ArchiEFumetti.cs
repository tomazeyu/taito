using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// La mappa viva (passo C2, T23): archi tra le persone, punto in testa a chi riceve, fumetti di chi parla e di chi
    /// ascolta, linee punteggiate verso i conoscenti della persona selezionata o sotto il mouse.
    /// Archi e linee sono disegnati nell'interfaccia sopra la mappa (sopra teste e stelle, sotto targhe e pannelli),
    /// con un filo scuro intorno; niente prende i clic. Tempo reale: in pausa scorrono come a 1x, con la guida aperta
    /// aspettano, con una partita nuova si svuotano. Con "Animazioni" spento compaiono interi e fermi, poi svaniscono.
    /// Le regole (quali archi, quando, quanti fumetti) stanno nelle classi pure <see cref="ArchiDaCause"/>,
    /// <see cref="CalendarioArchi"/> e <see cref="RegoleFumetti"/>; qui solo il disegno. Elementi riusati.
    /// [inventata per il gioco]
    /// </summary>
    public sealed class ArchiEFumetti
    {
        /// <summary>
        /// Vita di un arco (T26): si disegna in 0,45 s, resta fino a 1,05 s, poi in 0,6 s si ritira (la coda raggiunge
        /// la punta, invece di sbiadire).
        /// </summary>
        public const float SecondiDisegno = 0.45f, FinoA = 1.05f, SecondiRitiro = 0.6f;
        public const float VitaArco = FinoA + SecondiRitiro;

        /// <summary>Le onde ai piedi di chi riceve, quando l'arco arriva; la seconda parte un po' dopo.</summary>
        public const float SecondiOnda = 0.8f, RitardoSecondaOnda = 0.18f;

        /// <summary>Ombra dell'arco a terra.</summary>
        public const float OpacitaOmbra = 0.16f;

        /// <summary>Il fumetto entra con un piccolo ingrandimento.</summary>
        public const float ScalaIniziale = 0.86f, SecondiIngrandimento = 0.18f;

        /// <summary>Fumetto di chi parla e, piu' breve, di chi ascolta.</summary>
        public const float DurataParla = 1.5f, DurataAscolta = 1.0f;

        private static readonly Color FiloScuro = new Color(0.05f, 0.11f, 0.11f, 0.85f);
        private static readonly Color Conoscenti = new Color(0.95f, 0.92f, 0.84f, 0.95f);

        private sealed class ArcoVivo
        {
            public ArcoInPartenza Arco;
            public float Eta;

            /// <summary>E' arrivato (le onde partono una volta sola); disegna le onde (all'assemblea una per isolato).</summary>
            public bool Arrivato, Onda;
        }

        private sealed class Fumetto
        {
            public VisualElement Elemento, Ombra;
            public Label Testo, Numero;
            public int Persona;
            public float Eta, Durata;
            public bool Puntini;

            /// <summary>L'altro capo dell'arco: il fumetto sta dalla parte opposta, cosi' non copre l'arco ne' il punto.</summary>
            public (Capo Tipo, int Id, IdFazione Chi)? Altro;

            /// <summary>Una reazione con il numero (T25): su due righe, con la precedenza sui posti.</summary>
            public bool Precedenza;

            /// <summary>Il posto scelto (indice di <see cref="PostiDeiFumetti.Posti"/>), -1 se ancora nessuno.</summary>
            public int Posto = -1;

            /// <summary>Non ha trovato posto: resta nascosto fino alla fine, invece di comparire a meta'.</summary>
            public bool Nascosto;

            public readonly FumettoDaMettere Da = new FumettoDaMettere();
        }

        private readonly CalendarioArchi _calendario = new CalendarioArchi();
        private readonly RegoleFumetti _regole = new RegoleFumetti();
        private readonly System.Random _caso = new System.Random(7); // solo estetico: mai quello della partita
        private readonly Mappa _mappa;
        private readonly Disegno _disegno;
        private readonly VisualElement _stratoFumetti;
        private readonly List<ArcoVivo> _vivi = new List<ArcoVivo>();
        private readonly Stack<ArcoVivo> _scortaArchi = new Stack<ArcoVivo>();
        private readonly Dictionary<int, Fumetto> _fumetti = new Dictionary<int, Fumetto>();
        private readonly Stack<Fumetto> _scortaFumetti = new Stack<Fumetto>();
        private readonly List<(int Persona, float Tra, ArcoInPartenza Arco)> _inArrivo = new List<(int, float, ArcoInPartenza)>();
        private readonly List<int> _daTogliere = new List<int>();
        private readonly List<Fumetto> _ordine = new List<Fumetto>();
        private readonly List<FumettoDaMettere> _daMettere = new List<FumettoDaMettere>();
        private readonly List<int> _posti = new List<int>();
        private readonly List<Riquadro> _ostacoli = new List<Riquadro>();
        private readonly List<Riquadro> _targhe = new List<Riquadro>();
        private readonly List<Vector3> _testeNelMondo = new List<Vector3>();
        private readonly List<(float X, float Y)> _teste = new List<(float, float)>();
        private readonly Vector3[] _puntiSede = new Vector3[4];
        private readonly System.Func<IReadOnlyList<(float X, float Y)>> _leggiTeste;
        private Camera _camera;
        private IPanel _pannello;

        /// <summary>Secondi reali da quando c'e' questa mappa viva; e fino a quando dura l'onda dell'assemblea in ogni isolato.</summary>
        private float _orologio;
        private readonly Dictionary<int, float> _ondaDellIsolato = new Dictionary<int, float>();

        /// <summary>
        /// T35: il segno della voce del parco, uno per isolato che riceve davvero, dal parco migliore. Fuori dalla coda
        /// degli archi (non li ritarda), sottile, un po' trasparente e disegnato sotto di loro. Parte quando archi e
        /// fumetti di quella settimana sono finiti, anche in pausa; se intanto arriva lo scatto dopo, si salta.
        /// </summary>
        public const float SecondiDisegnoVoce = 0.8f, InizioRitiroVoce = 1.7f, VitaVoce = 2.5f, OpacitaVoce = 0.7f;

        private readonly List<(int Parco, int Isolato, IdFazione Chi, float Eta)> _voci = new List<(int, int, IdFazione, float)>();
        private readonly List<VoceArrivata> _vociInAttesa = new List<VoceArrivata>();
        private int _settimanaDelleVoci;

        public ArchiEFumetti(VisualElement stratoArchi, VisualElement stratoFumetti, Mappa mappa)
        {
            _mappa = mappa;
            _stratoFumetti = stratoFumetti;
            _disegno = new Disegno();
            stratoArchi.Add(_disegno);
            _leggiTeste = LeggiTeste;
        }

        /// <summary>Archi vivi e in coda, fumetti vivi: per i test e lo strumento delle schermate.</summary>
        public int ArchiVivi => _vivi.Count;
        public int ArchiInCoda => _calendario.InCoda;
        public int FumettiVivi => _fumetti.Count;
        public int VociVive => _voci.Count;
        public int VociInAttesa => _vociInAttesa.Count;

        /// <summary>
        /// T35: le voci arrivate nello scatto che ha chiuso questa settimana. Aspettano che archi e fumetti siano finiti;
        /// quelle ancora in attesa di uno scatto prima si saltano.
        /// </summary>
        public void Voci(IEnumerable<VoceArrivata> voci, int settimana)
        {
            _vociInAttesa.Clear();
            _vociInAttesa.AddRange(voci);
            _settimanaDelleVoci = settimana;
        }

        /// <summary>Niente archi (vivi, in coda o in arrivo) e niente fumetti: la mappa e' libera per il segno della voce.</summary>
        private bool MappaLibera => _vivi.Count == 0 && _calendario.InCoda == 0 && _inArrivo.Count == 0 && _fumetti.Count == 0;

        private void FaiPartireLeVoci(Partita partita)
        {
            if (_vociInAttesa.Count == 0) return;
            if (partita.Settimana != _settimanaDelleVoci)
            {
                _vociInAttesa.Clear(); // e' cominciata la settimana dopo: questa voce non si mostra piu'
                return;
            }

            if (!MappaLibera) return;
            foreach (VoceArrivata v in _vociInAttesa) _voci.Add((v.Parco, v.Isolato, v.Chi, 0f));
            _vociInAttesa.Clear();
        }

        public void Aggiungi(List<Arco> archi, bool dopoLoScatto, int velocita)
        {
            if (archi.Count == 0) return;
            if (dopoLoScatto) _calendario.DopoLoScatto(archi, velocita);
            else _calendario.DopoLAzione(archi);
        }

        /// <summary>Una reazione su una persona (frase e numero): diventa il suo fumetto, al posto di quello che aveva.</summary>
        public void Reazione(Reazione reazione)
        {
            Fumetto f = FumettoDi(reazione.Id);
            f.Puntini = false;
            f.Testo.text = reazione.Frase;
            Mostra(f.Numero, reazione.Numero != null);
            Precedenza(f, true);
            if (reazione.Numero != null)
            {
                f.Numero.text = reazione.Numero;
                f.Numero.style.color = Colori.DellaGrandezzaSulChiaro(reazione.Grandezza.Value);
            }

            f.Eta = 0f;
            f.Durata = ReazioniVisibili.Durata;
            _regole.Reazione(reazione.Id, f.Durata);
        }

        public void Svuota()
        {
            _calendario.Svuota();
            _regole.Svuota();
            foreach (ArcoVivo a in _vivi) _scortaArchi.Push(a);
            _vivi.Clear();
            _inArrivo.Clear();
            _voci.Clear();
            _vociInAttesa.Clear();
            foreach (Fumetto f in _fumetti.Values) Riponi(f);
            _fumetti.Clear();
            _disegno.Svuota();
        }

        /// <param name="secondi">Tempo reale del fotogramma (anche in pausa).</param>
        /// <param name="aspetta">La guida e' aperta: niente si muove.</param>
        /// <param name="conoscentiDi">La persona selezionata o sotto il mouse, per le linee dei conoscenti.</param>
        /// <param name="ostacoli">Riquadri delle reazioni degli isolati: i fumetti non ci vanno sopra.</param>
        /// <param name="targhe">Riquadri delle targhe: un fumetto ci va sopra solo se non c'e' di meglio.</param>
        public void Aggiorna(float secondi, bool aspetta, bool animazioni, Partita partita, Camera camera, IPanel pannello,
            int? conoscentiDi, IReadOnlyList<Rect> ostacoli, IReadOnlyList<Rect> targhe)
        {
            if (partita == null || camera == null || pannello == null) return;
            float dt = aspetta ? 0f : secondi;

            _regole.Avanza(dt);
            foreach (ArcoInPartenza nuovo in _calendario.Avanza(dt)) Parti(nuovo, animazioni);

            for (int i = _inArrivo.Count - 1; i >= 0; i--)
            {
                (int persona, float tra, ArcoInPartenza arco) = _inArrivo[i];
                tra -= dt;
                if (tra > 0f)
                {
                    _inArrivo[i] = (persona, tra, arco);
                    continue;
                }

                _inArrivo.RemoveAt(i);
                Arco a = arco.Arco;
                if (_fumetti.TryGetValue(persona, out Fumetto gia))
                {
                    // Ha gia' la reazione: frase e numero restano, il fumetto si sposta dall'altra parte dell'arco.
                    gia.Altro = (a.DaTipo, a.Da, a.Chi);
                    continue;
                }

                TipoFumetto tipo = _regole.Chiedi(persona, arco.Ascolta, DurataAscolta);
                if (tipo != TipoFumetto.Nessuno)
                    NuovoFumetto(persona, tipo, a.Spaventa, false, DurataAscolta).Altro = (a.DaTipo, a.Da, a.Chi);
            }

            _orologio += dt;
            for (int i = _voci.Count - 1; i >= 0; i--)
            {
                (int parco, int isolato, IdFazione chi, float eta) = _voci[i];
                eta += dt;
                if (eta >= VitaVoce) _voci.RemoveAt(i);
                else _voci[i] = (parco, isolato, chi, eta);
            }

            for (int i = _vivi.Count - 1; i >= 0; i--)
            {
                ArcoVivo v = _vivi[i];
                v.Eta += dt;
                if (!v.Arrivato && v.Eta >= SecondiDisegno) Arriva(v, animazioni);
                if (v.Eta < VitaArco) continue;
                _scortaArchi.Push(v);
                _vivi.RemoveAt(i);
            }

            MettiFumetti(dt, animazioni, camera, pannello, ostacoli, targhe);
            FaiPartireLeVoci(partita);
            Disegna(animazioni, partita, camera, pannello, conoscentiDi);
        }

        private void Parti(ArcoInPartenza nuovo, bool animazioni)
        {
            ArcoVivo vivo = _scortaArchi.Count > 0 ? _scortaArchi.Pop() : new ArcoVivo();
            vivo.Arco = nuovo;
            vivo.Eta = animazioni ? 0f : SecondiDisegno; // spente: l'arco c'e' gia' tutto
            vivo.Arrivato = false;
            vivo.Onda = false;
            if (!animazioni) Arriva(vivo, false);
            _vivi.Add(vivo);

            Arco a = nuovo.Arco;
            if (a.DaTipo == Capo.Persona && nuovo.Parla != TipoFumetto.Nessuno)
            {
                TipoFumetto tipo = _regole.Chiedi(a.Da, nuovo.Parla, DurataParla);
                if (tipo != TipoFumetto.Nessuno)
                    NuovoFumetto(a.Da, tipo, a.Spaventa, true, DurataParla).Altro = (a.ATipo, a.A, a.Chi);
            }

            if (a.ATipo == Capo.Persona && nuovo.Ascolta != TipoFumetto.Nessuno)
                _inArrivo.Add((a.A, animazioni ? SecondiDisegno : 0f, nuovo));
        }

        /// <summary>L'arco arriva: le onde partono, ma all'assemblea una sola per isolato; spente le animazioni, nessuna.</summary>
        private void Arriva(ArcoVivo v, bool animazioni)
        {
            v.Arrivato = true;
            Arco a = v.Arco.Arco;
            if (!animazioni || a.ATipo == Capo.Sede) return;
            if (a.ATipo == Capo.CentroIsolato)
            {
                if (_ondaDellIsolato.TryGetValue(a.A, out float fino) && fino > _orologio) return;
                _ondaDellIsolato[a.A] = _orologio + SecondiOnda;
            }

            v.Onda = true;
        }

        private static Color Colore(IdFazione chi) => chi == IdFazione.Giocatore ? Colori.TuSeguaci : Colori.RivaleSeguaci;

        // --- Fumetti ---

        private Fumetto FumettoDi(int persona)
        {
            if (_fumetti.TryGetValue(persona, out Fumetto f)) return f;
            f = _scortaFumetti.Count > 0 ? _scortaFumetti.Pop() : Crea();
            f.Persona = persona;
            f.Altro = null;
            f.Posto = -1;
            f.Nascosto = false;
            f.Elemento.style.opacity = 0f;
            f.Ombra.style.opacity = 0f;
            _stratoFumetti.Add(f.Ombra);
            _stratoFumetti.Add(f.Elemento);
            _fumetti.Add(persona, f);
            return f;
        }

        private static Fumetto Crea()
        {
            // L'ombra e' un elemento a parte, sotto il fumetto: UI Toolkit non ha ombre.
            var f = new Fumetto { Elemento = Blocco("fumetto"), Ombra = Blocco("fumetto-ombra") };
            f.Elemento.pickingMode = PickingMode.Ignore;
            f.Ombra.pickingMode = PickingMode.Ignore;
            f.Testo = Testo("", "fumetto-testo");
            f.Numero = Testo("", "fumetto-numero");
            f.Elemento.Add(f.Testo);
            f.Elemento.Add(f.Numero);
            VisualElement coda = Blocco("fumetto-coda");
            coda.pickingMode = PickingMode.Ignore;
            f.Elemento.Add(coda);
            return f;
        }

        private Fumetto NuovoFumetto(int persona, TipoFumetto tipo, bool spaventa, bool parla, float durata)
        {
            Fumetto f = FumettoDi(persona);
            f.Puntini = tipo == TipoFumetto.Puntini;
            f.Testo.text = f.Puntini ? "• • •" : FraseNuova(spaventa, parla, f);
            Mostra(f.Numero, false);
            Precedenza(f, false);
            f.Eta = 0f;
            f.Durata = durata;
            return f;
        }

        /// <summary>Una frase che non e' gia' in un altro fumetto: due fumetti uguali vicini sembrano un errore.</summary>
        private string FraseNuova(bool spaventa, bool parla, Fumetto nuovo)
        {
            string frase = Frasi.Fumetto(spaventa, parla, _caso);
            for (int prova = 0; prova < 8 && InUnAltro(frase, nuovo); prova++)
                frase = Frasi.Fumetto(spaventa, parla, _caso);
            return frase;
        }

        private bool InUnAltro(string frase, Fumetto nuovo)
        {
            foreach (Fumetto altro in _fumetti.Values)
                if (altro != nuovo && altro.Testo.text == frase) return true;
            return false;
        }

        /// <summary>Con la reazione il fumetto va su due righe strette e cerca di nuovo il posto (cambia misura).</summary>
        private static void Precedenza(Fumetto f, bool precedenza)
        {
            f.Precedenza = precedenza;
            f.Elemento.EnableInClassList("fumetto-reazione", precedenza);
            f.Posto = -1;
            f.Nascosto = false;
        }

        private void Riponi(Fumetto f)
        {
            f.Elemento.RemoveFromHierarchy();
            f.Ombra.RemoveFromHierarchy();
            _scortaFumetti.Push(f);
        }

        /// <summary>
        /// Ogni fotogramma: eta', trasparenza e posto di ogni fumetto. I posti li sceglie <see cref="PostiDeiFumetti"/>
        /// (T25) tenendo conto insieme di fumetti, reazioni degli isolati e bandierine, anche mentre svaniscono.
        /// </summary>
        private void MettiFumetti(float dt, bool animazioni, Camera camera, IPanel pannello, IReadOnlyList<Rect> ostacoli,
            IReadOnlyList<Rect> targhe)
        {
            _daTogliere.Clear();
            _ordine.Clear();
            foreach (Fumetto f in _fumetti.Values)
            {
                f.Eta += dt;
                if (f.Eta >= f.Durata) _daTogliere.Add(f.Persona);
                else if (f.Nascosto) f.Elemento.style.opacity = f.Ombra.style.opacity = 0f;
                else _ordine.Add(f);
            }

            foreach (int persona in _daTogliere)
            {
                Riponi(_fumetti[persona]);
                _fumetti.Remove(persona);
            }

            if (_ordine.Count == 0) return;
            _camera = camera;
            _pannello = pannello;

            _daMettere.Clear();
            foreach (Fumetto f in _ordine)
            {
                if (f.Puntini) f.Testo.text = animazioni ? Puntini(f.Eta) : "• • •";
                Vector2 punto = RuntimePanelUtils.CameraTransformWorldToPanel(pannello,
                    _mappa.SopraLaPedina(f.Persona) + Vector3.up * 0.08f, camera);
                FumettoDaMettere d = f.Da;
                d.Persona = f.Persona;
                d.X = punto.x;
                d.Y = punto.y;
                d.Larga = float.IsNaN(f.Elemento.layout.width) ? 0f : f.Elemento.layout.width;
                d.Alta = float.IsNaN(f.Elemento.layout.height) ? 0f : f.Elemento.layout.height;
                d.Precedenza = f.Precedenza;
                d.Puntini = f.Puntini;
                d.PostoPrima = f.Posto;
                // Dalla parte opposta all'altro capo dell'arco; senza arco, a destra.
                d.Lato = 1f;
                if (f.Altro.HasValue)
                {
                    (Capo tipo, int id, IdFazione chi) = f.Altro.Value;
                    Vector2 altro = RuntimePanelUtils.CameraTransformWorldToPanel(pannello, Punto(tipo, id, chi), camera);
                    d.Lato = altro.x > punto.x ? -1f : 1f;
                }

                _daMettere.Add(d);
            }

            _ostacoli.Clear();
            foreach (Rect o in ostacoli) _ostacoli.Add(new Riquadro(o.x, o.y, o.width, o.height));
            foreach (IdFazione fazione in new[] { IdFazione.Giocatore, IdFazione.Rivale })
                if (_mappa.PuntiDellaSede(fazione, _puntiSede)) _ostacoli.Add(Bandierina(pannello, camera));
            _targhe.Clear();
            if (targhe != null)
                foreach (Rect o in targhe) _targhe.Add(new Riquadro(o.x, o.y, o.width, o.height));

            PostiDeiFumetti.Scegli(_daMettere, _ostacoli, _targhe, _leggiTeste, _posti);

            for (int i = 0; i < _ordine.Count; i++)
            {
                Fumetto f = _ordine[i];
                FumettoDaMettere d = _daMettere[i];
                int posto = _posti[i];
                if (posto < 0)
                {
                    // Senza posto non si mostra; se era gia' misurato, non ricompare a meta' della sua vita.
                    f.Elemento.style.opacity = f.Ombra.style.opacity = 0f;
                    if (d.Larga > 0f && !f.Precedenza) f.Nascosto = true;
                    continue;
                }

                f.Posto = posto;
                // Compare in 0,15 s (subito se le animazioni sono spente), svanisce nell'ultimo 0,4 s.
                float entra = animazioni ? Mathf.Clamp01(f.Eta / 0.15f) : 1f;
                float opacita = Mathf.Min(entra, Mathf.Clamp01((f.Durata - f.Eta) / 0.4f));
                Riquadro r = PostiDeiFumetti.Posto(d, posto);
                Vector2 locale = _stratoFumetti.WorldToLocal(new Vector2(r.X, r.Y));
                float lato = PostiDeiFumetti.LatoDelPosto(d, posto);
                IStyle coda = f.Elemento[2].style;
                coda.left = lato > 0 ? PostiDeiFumetti.Coda - 5f : StyleKeyword.Auto;
                coda.right = lato > 0 ? StyleKeyword.Auto : PostiDeiFumetti.Coda - 5f;

                // Entra ingrandendosi da 86% a 100% in 0,18 s, attorno alla coda (spente le animazioni, subito intero).
                float k = animazioni ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(f.Eta / SecondiIngrandimento)) : 1f;
                float scala = Mathf.Lerp(ScalaIniziale, 1f, k);
                var origine = new TransformOrigin(lato > 0 ? PostiDeiFumetti.Coda : d.Larga - PostiDeiFumetti.Coda, d.Alta);
                foreach (VisualElement e in new[] { f.Elemento, f.Ombra })
                {
                    e.style.opacity = opacita;
                    e.style.scale = new Scale(new Vector3(scala, scala, 1f));
                    e.style.transformOrigin = origine;
                }

                f.Elemento.style.left = locale.x;
                f.Elemento.style.top = locale.y;
                f.Ombra.style.left = locale.x;
                f.Ombra.style.top = locale.y + 3f;
                f.Ombra.style.width = d.Larga;
                f.Ombra.style.height = d.Alta;
            }
        }

        /// <summary>Il riquadro della bandierina nel pannello, con 3 pixel di margine.</summary>
        private Riquadro Bandierina(IPanel pannello, Camera camera)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (Vector3 p in _puntiSede)
            {
                Vector2 s = RuntimePanelUtils.CameraTransformWorldToPanel(pannello, p, camera);
                x0 = Mathf.Min(x0, s.x);
                y0 = Mathf.Min(y0, s.y);
                x1 = Mathf.Max(x1, s.x);
                y1 = Mathf.Max(y1, s.y);
            }

            return new Riquadro(x0 - 3f, y0 - 3f, x1 - x0 + 6f, y1 - y0 + 6f);
        }

        /// <summary>Le teste di tutti, nel pannello: lette solo se un fumetto cerca posto, una volta per fotogramma.</summary>
        private IReadOnlyList<(float X, float Y)> LeggiTeste()
        {
            _mappa.CentriDelleTeste(_testeNelMondo);
            _teste.Clear();
            foreach (Vector3 testa in _testeNelMondo)
            {
                Vector2 s = RuntimePanelUtils.CameraTransformWorldToPanel(_pannello, testa, _camera);
                _teste.Add((s.x, s.y));
            }

            return _teste;
        }

        private static string Puntini(float eta)
        {
            int quanti = 1 + (int)(eta / 0.3f) % 3;
            return quanti == 1 ? "•" : quanti == 2 ? "• •" : "• • •";
        }

        // --- Archi e linee ---

        private void Disegna(bool animazioni, Partita partita, Camera camera, IPanel pannello, int? conoscentiDi)
        {
            _disegno.Inizia();
            // Prima le voci del parco: i tratti dopo, gli archi delle azioni, ci passano sopra.
            foreach ((int parco, int isolato, IdFazione chi, float eta) in _voci)
            {
                Tratto t = _disegno.NuovoTratto();
                t.Colore = Colore(chi);
                t.Alfa = OpacitaVoce;
                t.Schegge = false;
                t.Leggero = true;
                t.A = animazioni ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(eta / SecondiDisegnoVoce)) : 1f;
                t.Da = animazioni && eta > InizioRitiroVoce
                    ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((eta - InizioRitiroVoce) / (VitaVoce - InizioRitiroVoce))) : 0f;
                t.Partenza = Nastri.LargaPartenza * 0.5f;
                t.Arrivo = Nastri.LargaArrivo * 0.5f;
                t.ConOmbra = false;
                Curva(t.Punti, Mappa.CentroParco(parco, 0.1f, partita?.Quartiere.Isolati[parco].LottoParco ?? 0), Punto(Capo.CentroIsolato, isolato, chi), 0.3f, 0.2f, camera, pannello);
                t.Lunghezza = Nastri.Frazioni(t.Punti, t.Frazioni);
            }

            foreach (ArcoVivo v in _vivi)
            {
                Arco a = v.Arco.Arco;
                bool sottile = v.Arco.Sottile;
                Color colore = Colore(a.Chi);
                Vector3 da = Punto(a.DaTipo, a.Da, a.Chi), verso = Punto(a.ATipo, a.A, a.Chi);

                // Cresce dalla partenza, resta, poi la coda raggiunge la punta. Spente le animazioni: intero e fermo.
                float fine = animazioni ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(v.Eta / SecondiDisegno)) : 1f;
                float inizio = animazioni && v.Eta > FinoA ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((v.Eta - FinoA) / SecondiRitiro)) : 0f;

                Tratto t = _disegno.NuovoTratto();
                t.Colore = colore;
                t.Alfa = 1f;
                t.Leggero = false;
                t.Schegge = a.Spaventa;
                t.Da = inizio;
                t.A = fine;
                // Azioni su molte persone: meta' larghezza e niente ombra.
                float meta = sottile ? 0.5f : 1f;
                t.Partenza = Nastri.LargaPartenza * meta;
                t.Arrivo = Nastri.LargaArrivo * meta;
                t.ConOmbra = !sottile;
                Curva(t.Punti, da, verso, 0.45f, 0.25f, camera, pannello);
                t.Lunghezza = Nastri.Frazioni(t.Punti, t.Frazioni);
                if (t.ConOmbra) Terra(t.Ombra, Terra(a.DaTipo, a.Da, a.Chi), Terra(a.ATipo, a.A, a.Chi), camera, pannello);

                if (v.Onda && animazioni)
                {
                    float tempo = v.Eta - SecondiDisegno;
                    bool doppia = !sottile && a.ATipo == Capo.Persona;
                    Vector3 piedi = Terra(a.ATipo, a.A, a.Chi);
                    Onda(piedi, tempo, 0f, colore, camera, pannello);
                    if (doppia) Onda(piedi, tempo, RitardoSecondaOnda, colore, camera, pannello);
                }
            }

            if (conoscentiDi.HasValue)
            {
                Vector3 da = _mappa.SopraLaPedina(conoscentiDi.Value);
                foreach (int c in partita.Quartiere.Rete.Conoscenti(conoscentiDi.Value))
                {
                    Linea linea = _disegno.Nuova();
                    linea.Colore = Conoscenti;
                    linea.Alfa = 1f;
                    linea.Larghezza = 1.5f;
                    linea.Trattino = 2f;
                    linea.Vuoto = 5f;
                    linea.Fatto = 1f;
                    Curva(linea.Punti, da, _mappa.SopraLaPedina(c), 0.2f, 0.1f, camera, pannello);
                }
            }

            _disegno.Fine();
        }

        /// <summary>Un'onda ellittica a terra che si allarga e svanisce; <paramref name="ritardo"/> per la seconda.</summary>
        private void Onda(Vector3 centro, float tempo, float ritardo, Color colore, Camera camera, IPanel pannello)
        {
            float u = (tempo - ritardo) / (SecondiOnda - ritardo);
            if (u < 0f || u >= 1f) return;
            float raggio = Mathf.Lerp(0.1f, 0.42f, 1f - (1f - u) * (1f - u));
            Giro g = _disegno.NuovoGiro();
            g.Colore = new Color(colore.r, colore.g, colore.b, 0.9f * (1f - u));
            g.Punti.Clear();
            const int lati = 24;
            for (int k = 0; k < lati; k++)
            {
                float ang = 2f * Mathf.PI * k / lati;
                Vector3 p = centro + new Vector3(Mathf.Cos(ang) * raggio, 0f, Mathf.Sin(ang) * raggio);
                g.Punti.Add(_disegno.WorldToLocal(RuntimePanelUtils.CameraTransformWorldToPanel(pannello, p, camera)));
            }
        }

        /// <summary>Il punto a terra sotto un capo dell'arco: i piedi della persona, il piede della bandierina, il blocco.</summary>
        private Vector3 Terra(Capo tipo, int id, IdFazione chi)
        {
            switch (tipo)
            {
                case Capo.Persona: return _mappa.PiediDellaPedina(id);
                case Capo.Sede: return _mappa.PiedeDellaSede(chi);
                default: return Mappa.CentroIsolato(id) + Vector3.up * Mappa.AltezzaBlocco;
            }
        }

        /// <summary>L'ombra a terra: la retta tra i due piedi, con gli stessi passi della curva.</summary>
        private void Terra(List<Vector2> punti, Vector3 da, Vector3 verso, Camera camera, IPanel pannello)
        {
            punti.Clear();
            for (int i = 0; i <= Passi; i++)
            {
                Vector3 p = Vector3.Lerp(da, verso, (float)i / Passi);
                punti.Add(_disegno.WorldToLocal(RuntimePanelUtils.CameraTransformWorldToPanel(pannello, p, camera)));
            }
        }

        private Vector3 Punto(Capo tipo, int id, IdFazione chi)
        {
            switch (tipo)
            {
                case Capo.Persona: return _mappa.SopraLaPedina(id);
                case Capo.Sede: return _mappa.PuntaDellaSede(chi);
                default: return Mappa.CentroIsolato(id) + Vector3.up * (Mappa.AltezzaBlocco + 0.25f);
            }
        }

        private const int Passi = 24;

        /// <summary>Una curva da a verso, alta al centro <paramref name="alta"/> piu' <paramref name="perUnita"/> per unita' di distanza.</summary>
        private void Curva(List<Vector2> punti, Vector3 da, Vector3 verso, float alta, float perUnita, Camera camera, IPanel pannello)
        {
            float distanza = Vector2.Distance(new Vector2(da.x, da.z), new Vector2(verso.x, verso.z));
            Vector3 cima = (da + verso) / 2f + Vector3.up * (alta + perUnita * distanza);
            punti.Clear();
            for (int i = 0; i <= Passi; i++)
            {
                float t = (float)i / Passi;
                Vector3 p = (1 - t) * (1 - t) * da + 2 * (1 - t) * t * cima + t * t * verso;
                punti.Add(_disegno.WorldToLocal(RuntimePanelUtils.CameraTransformWorldToPanel(pannello, p, camera)));
            }
        }

        /// <summary>Una linea punteggiata dei conoscenti da disegnare in questo fotogramma (riusata).</summary>
        private sealed class Linea
        {
            public readonly List<Vector2> Punti = new List<Vector2>();
            public Color Colore;
            public float Alfa, Larghezza, Trattino, Vuoto, Fatto;
        }

        /// <summary>Un arco a nastro (o a schegge) da disegnare in questo fotogramma (riusato).</summary>
        private sealed class Tratto
        {
            public readonly List<Vector2> Punti = new List<Vector2>(), Ombra = new List<Vector2>();
            public readonly List<float> Frazioni = new List<float>();
            public float Lunghezza, Da, A, Partenza, Arrivo;
            public Color Colore;
            public bool Schegge, ConOmbra;

            /// <summary>T35: la voce del parco, piu' trasparente e senza il filo chiaro.</summary>
            public float Alfa = 1f;
            public bool Leggero;
        }

        /// <summary>Un'onda a terra (riusata).</summary>
        private sealed class Giro
        {
            public readonly List<Vector2> Punti = new List<Vector2>();
            public Color Colore;
        }

        /// <summary>
        /// Lo strato che disegna con Painter2D: prima le ombre a terra, poi le onde, poi gli archi (bordo scuro, colore,
        /// filo chiaro), infine le linee dei conoscenti.
        /// </summary>
        private sealed class Disegno : VisualElement
        {
            private static readonly Color ColoreOmbra = new Color(0f, 0f, 0f, OpacitaOmbra);
            private readonly List<Linea> _linee = new List<Linea>();
            private readonly List<Tratto> _tratti = new List<Tratto>();
            private readonly List<Giro> _giri = new List<Giro>();
            private int _usate, _tracciati, _onde, _primaInTutto;

            public Disegno()
            {
                pickingMode = PickingMode.Ignore;
                style.position = Position.Absolute;
                style.left = style.top = style.right = style.bottom = 0;
                generateVisualContent += Genera;
            }

            public void Inizia() => _usate = _tracciati = _onde = 0;

            public Linea Nuova()
            {
                if (_usate == _linee.Count) _linee.Add(new Linea());
                return _linee[_usate++];
            }

            public Tratto NuovoTratto()
            {
                if (_tracciati == _tratti.Count) _tratti.Add(new Tratto());
                return _tratti[_tracciati++];
            }

            public Giro NuovoGiro()
            {
                if (_onde == _giri.Count) _giri.Add(new Giro());
                return _giri[_onde++];
            }

            public void Fine()
            {
                // Si ridisegna solo se c'e' qualcosa, o se c'era nel fotogramma prima.
                int tutto = _usate + _tracciati + _onde;
                if (tutto > 0 || _primaInTutto > 0) MarkDirtyRepaint();
                _primaInTutto = tutto;
            }

            public void Svuota()
            {
                _usate = _tracciati = _onde = 0;
                MarkDirtyRepaint();
            }

            private void Genera(MeshGenerationContext contesto)
            {
                Painter2D p = contesto.painter2D;
                p.lineJoin = LineJoin.Round;
                p.lineCap = LineCap.Round;

                for (int i = 0; i < _tracciati; i++)
                {
                    Tratto t = _tratti[i];
                    if (!t.ConOmbra || t.Ombra.Count != t.Punti.Count) continue;
                    Forma(p, t, t.Ombra, ColoreOmbra, 0f);
                }

                for (int i = 0; i < _onde; i++) Nastri.Onda(p, _giri[i].Punti, _giri[i].Colore);

                for (int i = 0; i < _tracciati; i++)
                {
                    Tratto t = _tratti[i];
                    if (t.Punti.Count < 2) continue;
                    Forma(p, t, t.Punti, Trasparente(Nastri.BordoScuro, t.Alfa), Nastri.Bordo);
                    Forma(p, t, t.Punti, Trasparente(t.Colore, t.Alfa), 0f);
                    if (!t.Schegge && !t.Leggero && !MappaDiLegno.Accesa) Nastri.Filo(p, t.Punti, t.Frazioni, t.Da, t.A, Nastri.FiloChiaro, t.Partenza < Nastri.LargaPartenza ? 0.6f : 1f);
                }

                for (int i = 0; i < _usate; i++)
                {
                    Linea l = _linee[i];
                    if (l.Alfa <= 0f || l.Punti.Count < 2) continue;
                    var filo = new Color(FiloScuro.r, FiloScuro.g, FiloScuro.b, FiloScuro.a * l.Alfa);
                    var colore = new Color(l.Colore.r, l.Colore.g, l.Colore.b, l.Colore.a * l.Alfa);
                    Traccia(p, l, filo, l.Larghezza + 2.5f);
                    Traccia(p, l, colore, l.Larghezza);
                }
            }

            private static Color Trasparente(Color c, float alfa) => new Color(c.r, c.g, c.b, c.a * alfa);

            private static void Forma(Painter2D p, Tratto t, List<Vector2> punti, Color colore, float allarga)
            {
                if (MappaDiLegno.Accesa)
                {
                    // Paese di legno: perle al posto del nastro, rombi al posto delle schegge.
                    Nastri.Perle(p, punti, t.Frazioni, t.Lunghezza, t.Da, t.A, t.Partenza, t.Arrivo, colore, allarga, t.Schegge);
                }
                else if (t.Schegge)
                {
                    // Le schegge dell'ombra seguono quelle dell'arco: stessa lunghezza.
                    Nastri.Schegge(p, punti, t.Frazioni, t.Lunghezza, t.Da, t.A, t.Partenza, t.Arrivo, colore, allarga);
                }
                else
                {
                    Nastri.Nastro(p, punti, t.Frazioni, t.Da, t.A, t.Partenza, t.Arrivo, colore, allarga);
                }
            }

            /// <summary>La linea fino a <see cref="Linea.Fatto"/> della sua lunghezza, piena o a trattini.</summary>
            private static void Traccia(Painter2D p, Linea l, Color colore, float larghezza)
            {
                p.strokeColor = colore;
                p.lineWidth = larghezza;
                p.BeginPath();

                float totale = 0f;
                for (int i = 1; i < l.Punti.Count; i++) totale += Vector2.Distance(l.Punti[i - 1], l.Punti[i]);
                float fino = totale * l.Fatto, fatta = 0f;
                bool pieno = l.Trattino <= 0f;
                float ciclo = l.Trattino + l.Vuoto;
                p.MoveTo(l.Punti[0]);
                for (int i = 1; i < l.Punti.Count && fatta < fino; i++)
                {
                    Vector2 a = l.Punti[i - 1], b = l.Punti[i];
                    float tratto = Vector2.Distance(a, b);
                    if (tratto <= 0f) continue;
                    float fineTratto = Mathf.Min(tratto, fino - fatta);
                    if (pieno)
                    {
                        p.LineTo(Vector2.Lerp(a, b, fineTratto / tratto));
                    }
                    else
                    {
                        // Trattini lungo la linea: si accende nella prima parte di ogni ciclo.
                        float s = 0f;
                        while (s < fineTratto)
                        {
                            float nelCiclo = (fatta + s) % ciclo;
                            bool acceso = nelCiclo < l.Trattino;
                            float passo = Mathf.Min(fineTratto - s, acceso ? l.Trattino - nelCiclo : ciclo - nelCiclo);
                            if (acceso)
                            {
                                p.MoveTo(Vector2.Lerp(a, b, s / tratto));
                                p.LineTo(Vector2.Lerp(a, b, (s + passo) / tratto));
                            }

                            s += Mathf.Max(passo, 0.01f);
                        }
                    }

                    fatta += tratto;
                }

                p.Stroke();
            }
        }
    }
}
