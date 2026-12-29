using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.Rendering;

namespace Taito.Gioco
{
    /// <summary>
    /// Legno intagliato (T70): i pezzi di <see cref="PezziIntagliati"/> sulla mappa. Fuoco, assi del sabotaggio, festa,
    /// bandiere delle sedi, mosse del rivale, cartelli degli eventi: con la mappa di legno prendono il posto dei cubetti di
    /// prima, che restano per l'aspetto senza legno. Nessuno prende il clic. Con le animazioni spente stanno fermi.
    /// [inventata per il gioco]
    /// </summary>
    public sealed partial class Mappa
    {
        private sealed class SituazioneDiLegno
        {
            public GameObject Edificio;
            public bool Fuoco;
            public Transform Radice;
            public Transform[] Lingue;
            public float Fase;
        }

        private sealed class Festone
        {
            public Transform Radice;
            public readonly List<Transform> Bandierine = new List<Transform>();
        }

        private static readonly int Nero = Shader.PropertyToID("_Nero"), Luce = Shader.PropertyToID("_Luce");

        private readonly Dictionary<string, Mesh> _intagli = new Dictionary<string, Mesh>();
        private readonly Dictionary<(bool Edificio, int Id), SituazioneDiLegno> _situazioniDiLegno = new Dictionary<(bool, int), SituazioneDiLegno>();
        private readonly HashSet<(bool Edificio, int Id)> _situazioniVive = new HashSet<(bool, int)>();
        private readonly Dictionary<int, Festone> _festoni = new Dictionary<int, Festone>();
        private readonly HashSet<int> _festeDiLegno = new HashSet<int>();
        private readonly Dictionary<int, (PezziIntagliati.Cartello Quale, MeshFilter Filtro)> _cartelli = new Dictionary<int, (PezziIntagliati.Cartello, MeshFilter)>();
        private readonly Transform[] _sediDiLegno = new Transform[2], _bandiereDiLegno = new Transform[2];
        private readonly HashSet<GameObject> _anneriti = new HashSet<GameObject>();
        private Material _materialeIntagli;

        /// <summary>Il legno senza lo scuro ai piedi: i pezzi piccoli e quelli appesi non toccano terra a y = 0.</summary>
        private Material MaterialeIntagli
        {
            get
            {
                if (_materialeIntagli == null && MaterialeLegno != null)
                {
                    _materialeIntagli = new Material(MaterialeLegno) { name = "Legno intagliato" };
                    _materialeIntagli.SetFloat("_Piede", 0f);
                }

                return _materialeIntagli;
            }
        }

        private bool VuoleLegno => MappaDiLegno.Accesa && MaterialeLegno != null;

        private Mesh Intaglio(string nome, System.Func<Forma> fai)
        {
            if (!_intagli.TryGetValue(nome, out Mesh m) || m == null) _intagli[nome] = m = MeshDiLegno(fai(), nome);
            return m;
        }

        private Transform PezzoIntagliato(string nome, Transform padre, Mesh mesh, bool ombra = true)
        {
            var o = new GameObject(nome, typeof(MeshFilter), typeof(MeshRenderer));
            o.transform.SetParent(padre, false);
            o.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = o.GetComponent<MeshRenderer>();
            r.sharedMaterial = MaterialeIntagli;
            r.shadowCastingMode = ombra ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return o.transform;
        }

        private static Rgba DaColore(Color c) => new Rgba(c.r, c.g, c.b);

        private void SvuotaIntagliati()
        {
            _situazioniDiLegno.Clear();
            _situazioniVive.Clear();
            _festoni.Clear();
            _festeDiLegno.Clear();
            _cartelli.Clear();
            _anneriti.Clear();
            _sediDiLegno[0] = _sediDiLegno[1] = _bandiereDiLegno[0] = _bandiereDiLegno[1] = null;
        }

        // ---------------------------------------------------------------- fuoco e sabotaggio

        /// <summary>Un edificio brucia o e' sabotato: con il legno il segno e' intagliato (vero), altrimenti quello di prima (falso).</summary>
        private bool SituazioneInLegno((bool Edificio, int Id) chiave, GameObject oggetto, bool fuoco)
        {
            if (!VuoleLegno) return false;
            _situazioniVive.Add(chiave);
            if (!_situazioniDiLegno.TryGetValue(chiave, out SituazioneDiLegno s) || s.Fuoco != fuoco)
            {
                if (s != null && s.Radice != null) Togli(s.Radice.gameObject);
                s = new SituazioneDiLegno { Fuoco = fuoco, Fase = chiave.Id * 1.7f + (chiave.Edificio ? 0f : 0.9f) };
                s.Radice = new GameObject(fuoco ? "Incendio di legno" : "Sabotaggio di legno").transform;
                s.Radice.SetParent(transform, false);
                if (fuoco)
                {
                    PezzoIntagliato("brace", s.Radice, Intaglio("brace", PezziIntagliati.Brace));
                    s.Lingue = new Transform[PezziIntagliati.LingueDelFuoco];
                    for (int i = 0; i < s.Lingue.Length; i++)
                    {
                        int k = i;
                        Transform t = PezzoIntagliato(i == 0 ? "fumo" : $"fiamma {i}", s.Radice, Intaglio($"fuoco {i}", () => PezziIntagliati.Fuoco(k)));
                        (float x, float z) = PezziIntagliati.PostoDelFuoco(i);
                        t.localPosition = new Vector3(x, i == 0 ? 0.2f : 0.018f, z);
                        // Le fiamme danno un po' di luce propria: restano vive anche in ombra.
                        if (i > 0) MettiValore(t.GetComponent<MeshRenderer>(), Luce, 0.45f);
                        s.Lingue[i] = t;
                    }
                }
                else PezzoIntagliato("assi", s.Radice, Intaglio("sbarre", PezziIntagliati.Sbarre));

                _situazioniDiLegno[chiave] = s;
            }

            s.Edificio = oggetto;
            return true;
        }

        private void MettiValore(Renderer r, int quale, float valore)
        {
            r.GetPropertyBlock(_proprieta);
            _proprieta.SetFloat(quale, valore);
            r.SetPropertyBlock(_proprieta);
        }

        /// <summary>Ogni fotogramma: fuoco e assi sul tetto che si vede, girati verso chi guarda; le lingue ondeggiano, ognuna col suo ritmo.</summary>
        private void MuoviSituazioni(Quaternion guarda)
        {
            var neri = new HashSet<GameObject>();
            foreach (KeyValuePair<(bool Edificio, int Id), SituazioneDiLegno> kv in _situazioniDiLegno)
            {
                SituazioneDiLegno s = kv.Value;
                if (s.Radice == null) continue;
                bool vive = _legnoAcceso && _situazioniVive.Contains(kv.Key) && s.Edificio != null && s.Edificio.activeInHierarchy
                            && _legnoEdifici.TryGetValue(s.Edificio, out LegnoEdificio l) && l.Acceso && l.Fatto != null;
                Attiva(s.Radice.gameObject, vive);
                if (!vive) continue;
                l = _legnoEdifici[s.Edificio];
                Transform o = s.Edificio.transform;
                float tetto = l.Coperchio.enabled ? l.Fatto.TettoBasso : l.Fatto.Tetto;
                float largo = (l.Fatto.Largo > 0f ? l.Fatto.Largo : 0.8f) * (l.Fatto.GiaStretto ? 1f : o.localScale.x);
                float scala = Mathf.Clamp(largo / 0.95f, 0.5f, 1.15f);
                s.Radice.localPosition = o.localPosition + o.localRotation * new Vector3(0f, (tetto - 0.012f) * o.localScale.y, l.Fatto.Z);
                s.Radice.localRotation = guarda;
                s.Radice.localScale = Vector3.one * scala;
                if (!s.Fuoco) continue;

                neri.Add(s.Edificio);
                Annerisci(l, tetto);
                for (int i = 0; i < s.Lingue.Length; i++)
                {
                    float gira = 0f, alto = 1f;
                    if (Animazioni)
                    {
                        // Due onde di passo diverso: niente ripetizione che si nota, e niente scatti.
                        float t = _oraLegno * (i == 0 ? 1.1f : 2.1f + i * 0.43f) + s.Fase + i * 1.9f;
                        gira = (Mathf.Sin(t) * 0.7f + Mathf.Sin(t * 1.7f + 0.6f) * 0.3f) * (i == 0 ? 5f : 6.5f);
                        alto = 1f + 0.05f * Mathf.Sin(t * 1.3f + 1f);
                    }

                    s.Lingue[i].localRotation = Quaternion.Euler(0f, 0f, gira);
                    s.Lingue[i].localScale = new Vector3(1f, alto, 1f);
                }
            }

            foreach (GameObject prima in _anneriti)
                if (prima != null && !neri.Contains(prima) && _legnoEdifici.TryGetValue(prima, out LegnoEdificio l) && l.Radice != null)
                    foreach (MeshRenderer r in new[] { l.Basso, l.Alto, l.Coperchio }) MettiValore(r, Nero, 1000f);
            _anneriti.Clear();
            _anneriti.UnionWith(neri);
        }

        private void Annerisci(LegnoEdificio l, float tetto)
        {
            MettiValore(l.Basso, Nero, l.FAlto.sharedMesh != null && !l.Coperchio.enabled ? 1000f : tetto);
            MettiValore(l.Alto, Nero, l.Fatto.Tetto);
            MettiValore(l.Coperchio, Nero, l.Fatto.TettoBasso);
        }

        // ---------------------------------------------------------------- la festa

        private void FesteInLegno(HashSet<int> feste)
        {
            _festeDiLegno.Clear();
            if (!VuoleLegno) return;
            _festeDiLegno.UnionWith(feste);
            foreach (int isolato in feste)
            {
                if (_festoni.ContainsKey(isolato)) continue;
                const float quota = 0.85f;
                float fondo = LatoBlocco / 2f - 0.12f, mezzo = LatoBlocco / 2f - 0.2f;
                var f = new Festone { Radice = new GameObject($"Festa {isolato}: festone").transform };
                f.Radice.SetParent(transform, false);
                f.Radice.localPosition = CentroIsolato(isolato) + new Vector3(0f, AltezzaMarciapiede, fondo);
                PezzoIntagliato("pali e spago", f.Radice, Intaglio("pali della festa", () => PezziIntagliati.PaliDellaFesta(mezzo, quota)));
                const int quante = 19;
                for (int i = 0; i < quante; i++)
                {
                    int k = i;
                    float u = (i + 0.5f) / quante;
                    Transform b = PezzoIntagliato($"bandierina {i}", f.Radice, Intaglio($"bandierina {i % PezziIntagliati.ColoriFesta.Length}", () => PezziIntagliati.Bandierina(k)));
                    b.localPosition = new Vector3(-mezzo + 2f * mezzo * u, quota + PezziIntagliati.Spago(u), 0f);
                    f.Bandierine.Add(b);
                }

                _festoni[isolato] = f;
            }
        }

        private void MuoviFestoni()
        {
            foreach (KeyValuePair<int, Festone> kv in _festoni)
            {
                bool vivo = _legnoAcceso && _festeDiLegno.Contains(kv.Key);
                Attiva(kv.Value.Radice.gameObject, vivo);
                if (!vivo) continue;
                for (int i = 0; i < kv.Value.Bandierine.Count; i++)
                {
                    float u = (i + 0.5f) / kv.Value.Bandierine.Count;
                    // Lo spago scende e risale: ogni bandierina segue la sua pendenza.
                    float pende = Mathf.Atan(-PezziIntagliati.PancciaSpago * 4f * (1f - 2f * u) / (LatoBlocco - 0.4f)) * Mathf.Rad2Deg;
                    float dondola = Animazioni ? Mathf.Sin(_oraLegno * 2.4f + i * 0.8f) * 11f + Mathf.Sin(_oraLegno * 3.7f + i * 1.9f) * 4f : 4f * ((i % 3) - 1);
                    kv.Value.Bandierine[i].localRotation = Quaternion.Euler(0f, 0f, pende) * Quaternion.Euler(dondola, 0f, 0f);
                }
            }
        }

        // ---------------------------------------------------------------- le sedi

        private void MettiSediDiLegno()
        {
            for (int i = 0; i < 2; i++)
            {
                if (_sedi[i] == null) continue;
                if (_legnoAcceso && _sediDiLegno[i] == null)
                {
                    var f = (IdFazione)i;
                    Rgba colore = DaColore(f == IdFazione.Giocatore ? Colori.TuSeguaci : Colori.RivaleSeguaci);
                    _sediDiLegno[i] = PezzoIntagliato("Sede di legno", _sedi[i], Intaglio("asta della sede", () => PezziIntagliati.AstaDellaSede(AltezzaAsta)));
                    _bandiereDiLegno[i] = PezzoIntagliato("bandiera", _sediDiLegno[i],
                        Intaglio($"bandiera {f}", () => PezziIntagliati.BandieraDellaSede(LarghezzaStoffa, AltezzaStoffa - 0.07f, colore)));
                    _bandiereDiLegno[i].localPosition = new Vector3(0f, AltezzaAsta - 0.07f, 0f);
                }

                foreach (Transform t in _sedi[i])
                    if (t.name == "Asta" || t.name == "Stoffa") t.GetComponent<Renderer>().enabled = !_legnoAcceso;
                if (_sediDiLegno[i] == null) continue;
                Attiva(_sediDiLegno[i].gameObject, _legnoAcceso);
                _bandiereDiLegno[i].localRotation = Quaternion.Euler(0f, Animazioni ? Mathf.Sin(_oraLegno * 1.3f + i * 2f) * 5f : 0f, 0f);
            }
        }

        // ---------------------------------------------------------------- i cartelli degli eventi

        /// <summary>Il cartello di un isolato: l'influenza finche' c'e', lo sciopero, le elezioni; uno solo, in quest'ordine.</summary>
        private PezziIntagliati.Cartello CartelloDi(Isolato isolato)
        {
            Evento e = _partita.EventoInAttesa;
            bool influenza = e != null && e.Tipo == TipoEvento.Influenza && e.Isolati != null && Contiene(e.Isolati, isolato.Id);
            for (int i = _partita.FattiSituazioni.Count - 1; i >= 0 && !influenza; i--)
            {
                FattoSituazione f = _partita.FattiSituazioni[i];
                if (f.Settimana < _partita.SettimanaInCorso - SettimaneCartelloInfluenza) break;
                // La cura riporta la salute su e il cartello va via; chi aspetta se lo tiene finche' la salute resta bassa.
                influenza = f.Isolato == isolato.Id && isolato.Salute < _partita.Parametri.SaluteInfluenza
                            && (f.Tipo == TipoFattoSituazione.Contagio || (f.Tipo == TipoFattoSituazione.SceltaFatta && f.Storia == TipoEvento.Influenza));
            }

            if (influenza) return PezziIntagliati.Cartello.Influenza;
            foreach (Attivita a in isolato.Attivita)
                if (a.InSciopero) return PezziIntagliati.Cartello.Sciopero;
            // T71: un isolato che si e' unito a te, e il traguardo nel tuo isolato di partenza, per qualche settimana.
            for (int i = _partita.FattiSituazioni.Count - 1; i >= 0; i--)
            {
                FattoSituazione f = _partita.FattiSituazioni[i];
                if (f.Settimana < _partita.SettimanaInCorso - SettimaneCartelloTraguardo) break;
                if (f.Tipo == TipoFattoSituazione.IsolatoSiUnisce && f.Isolato == isolato.Id) return PezziIntagliati.Cartello.SiUnisce;
                if (f.Tipo == TipoFattoSituazione.Traguardo && isolato.Id == _partita.Fazione(IdFazione.Giocatore).IsolatoDiPartenza) return PezziIntagliati.Cartello.Traguardo;
            }

            return _partita.CampagnaElettorale ? PezziIntagliati.Cartello.Elezioni : PezziIntagliati.Cartello.Nessuno;
        }

        private const int SettimaneCartelloInfluenza = 4, SettimaneCartelloTraguardo = 3;

        private static bool Contiene(IReadOnlyList<int> lista, int id)
        {
            foreach (int i in lista)
                if (i == id) return true;
            return false;
        }

        private void AggiornaCartelli()
        {
            if (!VuoleLegno || _partita == null) return;
            foreach (Isolato isolato in _partita.Quartiere.Isolati)
            {
                PezziIntagliati.Cartello quale = CartelloDi(isolato);
                bool ce = _cartelli.TryGetValue(isolato.Id, out var c);
                if (!ce && quale == PezziIntagliati.Cartello.Nessuno) continue;
                if (!ce) c.Filtro = PezzoIntagliato($"Isolato {isolato.Id}: cartello", transform, null).GetComponent<MeshFilter>();
                c.Quale = quale;
                if (quale != PezziIntagliati.Cartello.Nessuno) c.Filtro.sharedMesh = Intaglio($"cartello {quale}", () => PezziIntagliati.FormaCartello(quale));
                _cartelli[isolato.Id] = c;
            }
        }

        /// <summary>
        /// I cartelli stanno sul marciapiede, all'angolo di lato rispetto a chi guarda e opposto alla sede: li' non
        /// coprono la gente in nessuna delle quattro viste.
        /// </summary>
        private void MettiCartelli(Quaternion guarda, Camera camera)
        {
            Vector3 sede = AngoloSede(camera != null ? -camera.transform.forward : new Vector3(-1f, 0f, -1f));
            float x = sede.x > 0f ? -1f : 1f;
            foreach (KeyValuePair<int, (PezziIntagliati.Cartello Quale, MeshFilter Filtro)> kv in _cartelli)
            {
                bool vivo = _legnoAcceso && kv.Value.Quale != PezziIntagliati.Cartello.Nessuno && Vista != Vista.Legami;
                Attiva(kv.Value.Filtro.gameObject, vivo);
                if (!vivo) continue;
                kv.Value.Filtro.transform.localPosition = CentroIsolato(kv.Key) + new Vector3(x * (LatoLotto / 2f + 0.12f), AltezzaMarciapiede, -(LatoLotto / 2f) + 0.5f);
                kv.Value.Filtro.transform.localRotation = guarda;
            }
        }

        // ---------------------------------------------------------------- le mosse del rivale

        /// <summary>Quanti pedoni marciano da un isolato all'altro, e a che altezza sta il suolo in un punto.</summary>
        private const int PedoniInMarcia = 5;

        private static float Suolo(Vector3 p)
        {
            for (int id = 0; id < Rete.NumeroIsolati; id++)
            {
                Vector3 c = CentroIsolato(id);
                if (Mathf.Abs(p.x - c.x) < LatoBlocco / 2f && Mathf.Abs(p.z - c.z) < LatoBlocco / 2f)
                    return Mathf.Abs(p.x - c.x) < LatoLotto / 2f && Mathf.Abs(p.z - c.z) < LatoLotto / 2f ? AltezzaBlocco : AltezzaMarciapiede;
            }

            return TavolaDiLegno.CimaIncrocio;
        }

        /// <summary>
        /// L'anello di legno arancio scende, si posa sull'isolato e si rialza; gli uomini spostati sono pedoni in fila che
        /// saltellano da dove vengono. Con le animazioni spente anello e pedoni stanno fermi al loro posto.
        /// </summary>
        private void MossaInLegno(SegnoMossa s, float t)
        {
            if (s.AnelloDiLegno == null)
            {
                Rgba colore = DaColore(Colori.RivaleSeguaci);
                s.AnelloDiLegno = PezzoIntagliato("Mossa del rivale: anello di legno", transform, Intaglio("anello della mossa", () => PezziIntagliati.AnelloDellaMossa(colore)));
                s.AnelloDiLegno.localScale = new Vector3(LatoBlocco * 0.44f, 1.5f, LatoBlocco * 0.44f);
                s.Pedoni = new Transform[PedoniInMarcia];
                for (int i = 0; i < s.Pedoni.Length; i++)
                    s.Pedoni[i] = PezzoIntagliato("Mossa del rivale: pedone", transform, Intaglio("pedone", () => PezziIntagliati.Pedone(colore)));
                foreach (Transform p in s.Pedoni) p.localScale = Vector3.one * 1.6f;
            }

            bool legno = _legnoAcceso && t < 1f;
            s.Anello.GetComponent<Renderer>().enabled = s.Scia.GetComponent<Renderer>().enabled = !_legnoAcceso;
            Attiva(s.AnelloDiLegno.gameObject, legno);
            bool conPedoni = legno && s.Scia.gameObject.activeSelf;
            foreach (Transform p in s.Pedoni) Attiva(p.gameObject, conPedoni);
            if (!legno) return;

            // Giu' nel primo quarto (con un rimbalzo piccolo), fermo, su nell'ultimo quinto.
            float su = !Animazioni ? 0f
                : t < 0.25f ? 1.6f * (1f - MovimentiDiLegno.Rimbalzo(t / 0.25f))
                : t > 0.8f ? 1.6f * Mathf.SmoothStep(0f, 1f, (t - 0.8f) / 0.2f) : 0f;
            s.AnelloDiLegno.localPosition = s.Centro + Vector3.up * (su - 0.025f);
            if (!conPedoni) return;
            Vector3 via = s.Centro - s.Da;
            for (int i = 0; i < s.Pedoni.Length; i++)
            {
                float u = Animazioni ? Mathf.Clamp01(t * 1.7f - i * 0.14f) : (i + 0.5f) / s.Pedoni.Length;
                Vector3 p = s.Da + via * u;
                p.y = Suolo(p) + (Animazioni && u > 0f && u < 1f ? Mathf.Abs(Mathf.Sin(u * via.magnitude * 2.6f)) * 0.16f : 0f);
                s.Pedoni[i].localPosition = p;
                Attiva(s.Pedoni[i].gameObject, u > 0f && (u < 1f || i == 0));
            }
        }

        // ---------------------------------------------------------------- tutti insieme

        /// <summary>Ogni fotogramma, dopo gli edifici: tutto quello che sta in questo file.</summary>
        private void MuoviIntagliati(Quaternion guarda, Camera camera)
        {
            MuoviSituazioni(guarda);
            MuoviFestoni();
            MettiSediDiLegno();
            MettiCartelli(guarda, camera);
        }
    }
}
