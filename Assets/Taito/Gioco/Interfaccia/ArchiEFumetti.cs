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
        /// <summary>Vita di un arco: si disegna, resta, svanisce (1,5 s in tutto).</summary>
        public const float SecondiDisegno = 0.4f, SecondiFermo = 0.5f, SecondiSvanisce = 0.6f;
        public const float VitaArco = SecondiDisegno + SecondiFermo + SecondiSvanisce;

        /// <summary>Fumetto di chi parla e, piu' breve, di chi ascolta.</summary>
        public const float DurataParla = 1.5f, DurataAscolta = 1.0f;

        /// <summary>Larghezza in pixel del pannello: arco, arco di un gruppo grande, filo scuro per parte.</summary>
        public const float Larghezza = 3.5f, LarghezzaSottile = 2f, Filo = 1.25f;

        private static readonly Color FiloScuro = new Color(0.05f, 0.11f, 0.11f, 0.85f);
        private static readonly Color Conoscenti = new Color(0.95f, 0.92f, 0.84f, 0.95f);
        private static readonly Color BordoNeutro = new Color(0.67f, 0.74f, 0.71f);

        private sealed class ArcoVivo
        {
            public ArcoInPartenza Arco;
            public float Eta;
        }

        private sealed class Fumetto
        {
            public VisualElement Elemento;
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

        public void Aggiungi(List<Arco> archi, bool dopoLoScatto, int velocita)
        {
            if (archi.Count == 0) return;
            if (dopoLoScatto) _calendario.DopoLoScatto(archi, velocita);
            else _calendario.DopoLAzione(archi);
        }

        /// <summary>Una reazione su una persona (frase e numero): diventa il suo fumetto, al posto di quello che aveva.</summary>
        public void Reazione(Reazione reazione, Color? bordo = null)
        {
            Fumetto f = FumettoDi(reazione.Id);
            f.Puntini = false;
            f.Testo.text = reazione.Frase;
            Mostra(f.Numero, reazione.Numero != null);
            Precedenza(f, true);
            if (reazione.Numero != null)
            {
                f.Numero.text = reazione.Numero;
                f.Numero.style.color = Colori.DellaGrandezza(reazione.Grandezza.Value);
            }

            Bordo(f, bordo ?? BordoNeutro);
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
                Color colore = Colore(arco.Arco.Chi);
                Arco a = arco.Arco;
                if (_fumetti.TryGetValue(persona, out Fumetto gia))
                {
                    // Ha gia' la reazione: frase e numero restano, il bordo dice chi ha agito.
                    Bordo(gia, colore);
                    gia.Altro = (a.DaTipo, a.Da, a.Chi);
                    continue;
                }

                TipoFumetto tipo = _regole.Chiedi(persona, arco.Ascolta, DurataAscolta);
                if (tipo != TipoFumetto.Nessuno)
                    NuovoFumetto(persona, tipo, a.Spaventa, false, colore, DurataAscolta).Altro = (a.DaTipo, a.Da, a.Chi);
            }

            for (int i = _vivi.Count - 1; i >= 0; i--)
            {
                _vivi[i].Eta += dt;
                if (_vivi[i].Eta < VitaArco) continue;
                _scortaArchi.Push(_vivi[i]);
                _vivi.RemoveAt(i);
            }

            MettiFumetti(dt, animazioni, camera, pannello, ostacoli, targhe);
            Disegna(animazioni, partita, camera, pannello, conoscentiDi);
        }

        private void Parti(ArcoInPartenza nuovo, bool animazioni)
        {
            ArcoVivo vivo = _scortaArchi.Count > 0 ? _scortaArchi.Pop() : new ArcoVivo();
            vivo.Arco = nuovo;
            vivo.Eta = animazioni ? 0f : SecondiDisegno; // spente: l'arco c'e' gia' tutto
            _vivi.Add(vivo);

            Arco a = nuovo.Arco;
            Color colore = Colore(a.Chi);
            if (a.DaTipo == Capo.Persona && nuovo.Parla != TipoFumetto.Nessuno)
            {
                TipoFumetto tipo = _regole.Chiedi(a.Da, nuovo.Parla, DurataParla);
                if (tipo != TipoFumetto.Nessuno)
                    NuovoFumetto(a.Da, tipo, a.Spaventa, true, colore, DurataParla).Altro = (a.ATipo, a.A, a.Chi);
            }

            if (a.ATipo == Capo.Persona && nuovo.Ascolta != TipoFumetto.Nessuno)
                _inArrivo.Add((a.A, animazioni ? SecondiDisegno : 0f, nuovo));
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
            _stratoFumetti.Add(f.Elemento);
            _fumetti.Add(persona, f);
            return f;
        }

        private static Fumetto Crea()
        {
            var f = new Fumetto { Elemento = Blocco("fumetto") };
            f.Elemento.pickingMode = PickingMode.Ignore;
            f.Testo = Testo("", "fumetto-testo");
            f.Numero = Testo("", "fumetto-numero");
            f.Elemento.Add(f.Testo);
            f.Elemento.Add(f.Numero);
            VisualElement coda = Blocco("fumetto-coda");
            coda.pickingMode = PickingMode.Ignore;
            f.Elemento.Add(coda);
            return f;
        }

        private Fumetto NuovoFumetto(int persona, TipoFumetto tipo, bool spaventa, bool parla, Color bordo, float durata)
        {
            Fumetto f = FumettoDi(persona);
            f.Puntini = tipo == TipoFumetto.Puntini;
            f.Testo.text = f.Puntini ? "• • •" : FraseNuova(spaventa, parla, f);
            Mostra(f.Numero, false);
            Precedenza(f, false);
            Bordo(f, bordo);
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

        private static void Bordo(Fumetto f, Color c)
        {
            IStyle s = f.Elemento.style;
            s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = c;
            IStyle coda = f.Elemento[2].style;
            coda.borderRightColor = coda.borderBottomColor = c;
        }

        private void Riponi(Fumetto f)
        {
            f.Elemento.RemoveFromHierarchy();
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
                else if (f.Nascosto) f.Elemento.style.opacity = 0f;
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
                    f.Elemento.style.opacity = 0f;
                    if (d.Larga > 0f && !f.Precedenza) f.Nascosto = true;
                    continue;
                }

                f.Posto = posto;
                // Compare in 0,15 s (subito se le animazioni sono spente), svanisce nell'ultimo 0,4 s.
                float entra = animazioni ? Mathf.Clamp01(f.Eta / 0.15f) : 1f;
                f.Elemento.style.opacity = Mathf.Min(entra, Mathf.Clamp01((f.Durata - f.Eta) / 0.4f));
                Riquadro r = PostiDeiFumetti.Posto(d, posto);
                Vector2 locale = _stratoFumetti.WorldToLocal(new Vector2(r.X, r.Y));
                f.Elemento.style.left = locale.x;
                f.Elemento.style.top = locale.y;
                float lato = PostiDeiFumetti.LatoDelPosto(d, posto);
                IStyle coda = f.Elemento[2].style;
                coda.left = lato > 0 ? PostiDeiFumetti.Coda - 5f : StyleKeyword.Auto;
                coda.right = lato > 0 ? StyleKeyword.Auto : PostiDeiFumetti.Coda - 5f;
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
            foreach (ArcoVivo v in _vivi)
            {
                Arco a = v.Arco.Arco;
                Vector3 da = Punto(a.DaTipo, a.Da, a.Chi), verso = Punto(a.ATipo, a.A, a.Chi);
                float fatto = animazioni ? Mathf.Clamp01(v.Eta / SecondiDisegno) : 1f;
                float alfa = Mathf.Clamp01((VitaArco - v.Eta) / SecondiSvanisce);
                Linea linea = _disegno.Nuova();
                linea.Colore = Colore(a.Chi);
                linea.Alfa = alfa;
                linea.Larghezza = v.Arco.Sottile ? LarghezzaSottile : Larghezza;
                linea.Trattino = a.Spaventa ? 9f : 0f;
                linea.Vuoto = 6f;
                linea.Fatto = fatto;
                linea.Punto = fatto >= 1f && a.ATipo == Capo.Persona;
                Curva(linea, da, verso, 0.45f, 0.25f, camera, pannello);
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
                    linea.Punto = false;
                    Curva(linea, da, _mappa.SopraLaPedina(c), 0.2f, 0.1f, camera, pannello);
                }
            }

            _disegno.Fine();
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

        /// <summary>Una curva da a verso, alta al centro <paramref name="alta"/> piu' <paramref name="perUnita"/> per unita' di distanza.</summary>
        private void Curva(Linea linea, Vector3 da, Vector3 verso, float alta, float perUnita, Camera camera, IPanel pannello)
        {
            float distanza = Vector2.Distance(new Vector2(da.x, da.z), new Vector2(verso.x, verso.z));
            Vector3 cima = (da + verso) / 2f + Vector3.up * (alta + perUnita * distanza);
            linea.Punti.Clear();
            const int passi = 20;
            for (int i = 0; i <= passi; i++)
            {
                float t = (float)i / passi;
                Vector3 p = (1 - t) * (1 - t) * da + 2 * (1 - t) * t * cima + t * t * verso;
                linea.Punti.Add(_disegno.WorldToLocal(RuntimePanelUtils.CameraTransformWorldToPanel(pannello, p, camera)));
            }
        }

        /// <summary>Una linea da disegnare in questo fotogramma (riusata).</summary>
        private sealed class Linea
        {
            public readonly List<Vector2> Punti = new List<Vector2>();
            public Color Colore;
            public float Alfa, Larghezza, Trattino, Vuoto, Fatto;
            public bool Punto;
        }

        /// <summary>Lo strato che disegna archi e linee con Painter2D: filo scuro sotto, colore sopra, punto in fondo.</summary>
        private sealed class Disegno : VisualElement
        {
            private readonly List<Linea> _linee = new List<Linea>();
            private int _usate, _usatePrima;

            public Disegno()
            {
                pickingMode = PickingMode.Ignore;
                style.position = Position.Absolute;
                style.left = style.top = style.right = style.bottom = 0;
                generateVisualContent += Genera;
            }

            public void Inizia() => _usate = 0;

            public Linea Nuova()
            {
                if (_usate == _linee.Count) _linee.Add(new Linea());
                return _linee[_usate++];
            }

            public void Fine()
            {
                // Si ridisegna solo se c'e' qualcosa, o se c'era nel fotogramma prima.
                if (_usate > 0 || _usatePrima > 0) MarkDirtyRepaint();
                _usatePrima = _usate;
            }

            public void Svuota()
            {
                _usate = 0;
                MarkDirtyRepaint();
            }

            private void Genera(MeshGenerationContext contesto)
            {
                Painter2D p = contesto.painter2D;
                p.lineJoin = LineJoin.Round;
                p.lineCap = LineCap.Round;
                for (int i = 0; i < _usate; i++)
                {
                    Linea l = _linee[i];
                    if (l.Alfa <= 0f || l.Punti.Count < 2) continue;
                    var filo = new Color(FiloScuro.r, FiloScuro.g, FiloScuro.b, FiloScuro.a * l.Alfa);
                    var colore = new Color(l.Colore.r, l.Colore.g, l.Colore.b, l.Colore.a * l.Alfa);
                    Traccia(p, l, filo, l.Larghezza + 2f * Filo);
                    Traccia(p, l, colore, l.Larghezza);
                    if (!l.Punto) continue;

                    Vector2 fine = l.Punti[l.Punti.Count - 1];
                    float r = l.Larghezza + 1.5f;
                    p.fillColor = filo;
                    p.BeginPath();
                    p.Arc(fine, r + Filo, Angle.Degrees(0), Angle.Degrees(360));
                    p.Fill();
                    p.fillColor = colore;
                    p.BeginPath();
                    p.Arc(fine, r, Angle.Degrees(0), Angle.Degrees(360));
                    p.Fill();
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
