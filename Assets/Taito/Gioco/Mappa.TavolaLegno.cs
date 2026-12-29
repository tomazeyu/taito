using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.Rendering;

namespace Taito.Gioco
{
    /// <summary>
    /// Paese di legno: la tavola (<see cref="TavolaDiLegno"/>) al posto del suolo di oggi. I blocchi di oggi restano con
    /// i loro collider (il clic funziona come prima) e tornano visibili, a tinta piatta, nelle viste a gradini (Qualita',
    /// Consenso, Paura, Soldi). Quando cambia chi tiene l'isolato, o la sua cura, le assi si rivoltano riga per riga.
    /// [inventata per il gioco]
    /// </summary>
    public sealed partial class Mappa
    {
        private const float DurataRiga = MovimentiDiLegno.DurataRiga, RitardoRiga = MovimentiDiLegno.RitardoRiga;

        private readonly struct ChiaveTavola
        {
            public ChiaveTavola(IdFazione? padrone, bool paura, StatoAspetto aspetto, bool luci)
            {
                Padrone = padrone;
                Paura = paura;
                Aspetto = aspetto;
                Luci = luci;
            }

            public IdFazione? Padrone { get; }
            public bool Paura { get; }
            public StatoAspetto Aspetto { get; }
            public bool Luci { get; }
            public bool StesseAssi(ChiaveTavola a) => a.Padrone == Padrone && a.Paura == Paura && a.Aspetto == Aspetto;
        }

        private sealed class TavolaIsolato
        {
            public MeshRenderer Base, Assi;
            public MeshFilter FBase, FAssi;
            public ChiaveTavola? Chiave;
            public Transform[] Righe;
            public Mesh[] Da, A;
            public float Giro = -1f; // < 0: ferme
        }

        private readonly List<Renderer> _fondaleDiOggi = new List<Renderer>();
        private readonly List<Renderer> _marciapiedi = new List<Renderer>();
        private readonly Dictionary<int, TavolaIsolato> _tavole = new Dictionary<int, TavolaIsolato>();
        private readonly Dictionary<(int, IdFazione?, bool, StatoAspetto, int), Mesh> _formeAssi = new Dictionary<(int, IdFazione?, bool, StatoAspetto, int), Mesh>();
        private readonly Dictionary<(IdFazione?, bool, StatoAspetto, bool), Mesh> _formeBase = new Dictionary<(IdFazione?, bool, StatoAspetto, bool), Mesh>();
        private GameObject _fondoDiLegno;

        /// <summary>Le viste che colorano il terreno a gradini: li' restano i blocchi di oggi, a tinta piatta.</summary>
        private bool VistaAGradini => Vista == Vista.Consenso || Vista == Vista.Paura || Vista == Vista.Soldi
                                      || (Vista == Vista.Qualita && _partita != null && _partita.Parametri.QualitaEMerito);

        private void SvuotaTavola()
        {
            _fondaleDiOggi.Clear();
            _marciapiedi.Clear();
            _tavole.Clear();
            _fondoDiLegno = null;
        }

        private Material _materialeFondo;

        private MeshRenderer PezzoDellaTavola(string nome, Transform padre, out MeshFilter filtro, bool ombre)
        {
            var o = new GameObject(nome, typeof(MeshFilter), typeof(MeshRenderer));
            o.transform.SetParent(padre, false);
            filtro = o.GetComponent<MeshFilter>();
            var r = o.GetComponent<MeshRenderer>();
            r.sharedMaterial = MaterialeLegno;
            r.shadowCastingMode = ombre ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return r;
        }

        private Mesh MeshAssi(int isolato, ChiaveTavola k, int riga)
        {
            var chiave = (isolato, k.Padrone, k.Paura, k.Aspetto, riga);
            if (!_formeAssi.TryGetValue(chiave, out Mesh m))
            {
                m = MeshDiLegno(TavolaDiLegno.FormaAssi(isolato, k.Padrone, k.Aspetto, k.Paura, riga), $"Assi {isolato} {riga}");
                _formeAssi[chiave] = m;
            }

            return m;
        }

        private Mesh MeshBase(ChiaveTavola k)
        {
            var chiave = (k.Padrone, k.Paura, k.Aspetto, k.Luci);
            if (!_formeBase.TryGetValue(chiave, out Mesh m))
            {
                m = MeshDiLegno(TavolaDiLegno.Isolato(k.Padrone, k.Aspetto, k.Luci, k.Paura), "Base dell'isolato");
                _formeBase[chiave] = m;
            }

            return m;
        }

        /// <summary>Chi tiene l'isolato e se con la paura (come <see cref="Colori.DellIsolato"/>), la cura, le luci.</summary>
        private ChiaveTavola ChiaveDi(Isolato isolato)
        {
            bool paura = false;
            if (isolato.TenutoDa.HasValue)
            {
                IdFazione f = isolato.TenutoDa.Value;
                int seguaci = 0, piegati = 0;
                foreach (Abitante a in isolato.Abitanti)
                {
                    Posizione p = _partita.PosizioneVista(a);
                    if (p.Segue(f)) seguaci++;
                    else if (p.SiPiega(f)) piegati++;
                }

                paura = piegati > seguaci;
            }

            StatoAspetto aspetto = AspettoIsolato.Di(isolato.Qualita, _partita.Parametri.QualitaEMerito, _partita.TipoDiQuartiere);
            bool luci = _partita.Parametri.IlluminarePossibile && _partita.Illuminato(isolato.Id) && !_partita.AlBuio(isolato.Id);
            return new ChiaveTavola(isolato.TenutoDa, paura, aspetto, luci);
        }

        /// <summary>Dopo ogni aggiornamento: la tavola al posto del suolo di oggi, o il suolo di oggi di nuovo.</summary>
        private void AggiornaTavola(float durata)
        {
            if (_partita == null || MaterialeLegno == null) return;
            bool legno = _legnoAcceso;
            foreach (Renderer r in _fondaleDiOggi) r.enabled = !legno;
            foreach (Renderer r in _marciapiedi) r.enabled = !legno;
            bool gradini = VistaAGradini;
            for (int i = 0; i < _blocchi.Count; i++) _blocchi[i].Renderer.enabled = !legno || gradini;

            if (legno && _fondoDiLegno == null)
            {
                MeshRenderer fondo = PezzoDellaTavola("Tavola di legno", transform, out MeshFilter f, true);
                f.sharedMesh = MeshDiLegno(TavolaDiLegno.Fondo(), "Tavola di legno");
                fondo.receiveShadows = true;
                MeshRenderer panno = PezzoDellaTavola("Tavola: panno", fondo.transform, out MeshFilter fp, false);
                fp.sharedMesh = MeshDiLegno(TavolaDiLegno.Tavolo(LatoSfondo), "Panno");
                // Nel fondo niente scuro ai piedi: il banco e la cornice cominciano sotto y = 0 e la fascia scura cadrebbe
                // a meta'; prato e strade restano chiari come nella bozza.
                if (_materialeFondo == null)
                {
                    _materialeFondo = new Material(MaterialeLegno) { name = "Legno del fondo" };
                    _materialeFondo.SetFloat("_Piede", 0f);
                }

                fondo.sharedMaterial = _materialeFondo;
                panno.sharedMaterial = _materialeFondo;
                panno.receiveShadows = true;

                // T70: gli attrezzi di chi costruisce il plastico, modellati in Blender e gia' al loro posto sul tappetino.
                foreach (Mesh attrezzi in Resources.LoadAll<Mesh>("Plastico/banco"))
                {
                    MeshRenderer b = PezzoDellaTavola("Tavola: banco", fondo.transform, out MeshFilter fb, true);
                    fb.sharedMesh = attrezzi;
                    b.receiveShadows = true;
                    b.sharedMaterial = _materialeFondo;
                    b.transform.localPosition = new Vector3(0f, TavolaDiLegno.CimaPanno, 0f);
                }
                _fondoDiLegno = fondo.gameObject;
            }

            if (_fondoDiLegno != null && _fondoDiLegno.activeSelf != legno) _fondoDiLegno.SetActive(legno);

            if (legno)
            {
                // Le decorazioni di oggi (cura, lampioni) le porta la tavola.
                foreach (GameObject o in _aspetti.Values) Attiva(o, false);
                foreach (Lampioni l in _lampioni.Values)
                    foreach (Renderer r in l.Pezzi) r.gameObject.SetActive(false);
            }

            bool gira = durata > 0f && Animazioni;
            foreach (Isolato isolato in _partita.Quartiere.Isolati)
            {
                if (!_tavole.TryGetValue(isolato.Id, out TavolaIsolato t))
                {
                    if (!legno) continue;
                    t = new TavolaIsolato();
                    var radice = new GameObject($"Isolato {isolato.Id}: tavola").transform;
                    radice.SetParent(transform, false);
                    radice.localPosition = CentroIsolato(isolato.Id);
                    t.Base = PezzoDellaTavola("base", radice, out t.FBase, true);
                    t.Assi = PezzoDellaTavola("assi", radice, out t.FAssi, true);
                    _tavole[isolato.Id] = t;
                }

                t.Base.transform.parent.gameObject.SetActive(legno);
                if (!legno) continue;

                ChiaveTavola k = ChiaveDi(isolato);
                bool cambiaAssi = t.Chiave.HasValue && !t.Chiave.Value.StesseAssi(k);
                if (cambiaAssi && gira)
                {
                    Rivolta(isolato.Id, t, t.Chiave.Value, k);
                    if (t.Chiave.Value.Aspetto != k.Aspetto) SaltaTutti(isolato.Id, 0.1f, MovimentiDiLegno.AltoQualita);
                    else SaltaConLeAssi(isolato.Id);
                }
                else if (cambiaAssi) FermaRighe(t);
                t.Chiave = k;
                t.FBase.sharedMesh = MeshBase(k);
                t.FAssi.sharedMesh = MeshAssi(isolato.Id, k, -1);
                t.Assi.enabled = !gradini && t.Giro < 0f;
                if (t.Righe != null)
                    foreach (Transform r in t.Righe) r.gameObject.SetActive(!gradini && t.Giro >= 0f);
            }

            ColoraTavola();
        }

        /// <summary>Le assi si rivoltano riga per riga, dal fondo: a meta' giro compaiono quelle nuove.</summary>
        private void Rivolta(int isolato, TavolaIsolato t, ChiaveTavola da, ChiaveTavola a)
        {
            if (t.Righe == null)
            {
                t.Righe = new Transform[TavolaDiLegno.Righe];
                for (int i = 0; i < t.Righe.Length; i++)
                {
                    MeshRenderer r = PezzoDellaTavola($"riga {i}", t.Base.transform.parent, out _, false);
                    (float z, float y) = TavolaDiLegno.CentroRiga(i);
                    r.transform.localPosition = new Vector3(0f, y, z);
                    t.Righe[i] = r.transform;
                }

                t.Da = new Mesh[t.Righe.Length];
                t.A = new Mesh[t.Righe.Length];
            }

            for (int i = 0; i < t.Righe.Length; i++)
            {
                t.Da[i] = MeshAssi(isolato, da, i);
                t.A[i] = MeshAssi(isolato, a, i);
                t.Righe[i].GetComponent<MeshFilter>().sharedMesh = t.Da[i];
                t.Righe[i].localRotation = Quaternion.identity;
            }

            t.Giro = 0f;
            t.Assi.enabled = false;
            foreach (Transform r in t.Righe) r.gameObject.SetActive(!VistaAGradini);
        }

        private static void FermaRighe(TavolaIsolato t)
        {
            t.Giro = -1f;
            if (t.Righe == null) return;
            foreach (Transform r in t.Righe) r.gameObject.SetActive(false);
        }

        /// <summary>Ogni fotogramma: le righe che si stanno rivoltando.</summary>
        private void MettiTavola(float dt)
        {
            if (!_legnoAcceso) return;
            foreach (TavolaIsolato t in _tavole.Values)
            {
                if (t.Giro < 0f) continue;
                t.Giro += dt;
                bool finito = true;
                for (int i = 0; i < t.Righe.Length; i++)
                {
                    float f = Mathf.Clamp01((t.Giro - i * RitardoRiga) / DurataRiga);
                    if (f < 1f) finito = false;
                    float e = f * f * (3f - 2f * f);
                    t.Righe[i].localRotation = Quaternion.Euler(e * 180f, 0f, 0f);
                    // Dopo meta' giro la faccia di sotto e' quella nuova: la riga si mostra gia' girata.
                    t.Righe[i].GetComponent<MeshFilter>().sharedMesh = e < 0.5f ? t.Da[i] : t.A[i];
                    if (e >= 0.5f) t.Righe[i].localRotation = Quaternion.Euler(e * 180f - 180f, 0f, 0f);
                }

                if (!finito) continue;
                FermaRighe(t);
                t.Assi.enabled = !VistaAGradini;
            }
        }

        /// <summary>T70: senza corrente le assi, gli edifici e le finestre diventano scuri e freddi, in tutte le viste col legno.</summary>
        private static readonly Color ColoreAlBuio = new Color(0.42f, 0.44f, 0.54f);

        /// <summary>Lo scuro dei non bersagli e del buio, sopra il legno (il colore sta nei vertici).</summary>
        private void ColoraTavola()
        {
            if (!_legnoAcceso || _partita == null) return;
            foreach (LegnoEdificio l in _legnoEdifici.Values)
            {
                if (l.Radice == null || !l.Acceso) continue;
                Color e = _partita.AlBuio(l.Isolato) ? ColoreAlBuio : Color.white;
                Colora(l.Basso, e);
                Colora(l.Alto, e);
                Colora(l.Coperchio, e);
            }

            foreach (Isolato isolato in _partita.Quartiere.Isolati)
            {
                if (!_tavole.TryGetValue(isolato.Id, out TavolaIsolato t)) continue;
                Color c = Color.white;
                if (_partita.AlBuio(isolato.Id)) c = ColoreAlBuio;
                if (_isolatiValidi != null && !_isolatiValidi.Contains(isolato.Id)) c = Scurito(c);
                Colora(t.Base, c);
                Colora(t.Assi, c);
                if (t.Righe != null)
                    foreach (Transform r in t.Righe) Colora(r.GetComponent<MeshRenderer>(), c);
            }
        }
    }
}
