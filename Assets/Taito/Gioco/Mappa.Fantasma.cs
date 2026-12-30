using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// Fermento 0.2: puntando una versione nel menu del lotto, l'edificio si vede in trasparenza dove andrebbe.
    /// Pezzi senza collider (non prendono il clic), con il materiale semitrasparente <see cref="MaterialeFantasma"/>.
    /// </summary>
    public sealed partial class Mappa
    {
        private const float TrasparenzaFantasma = 0.45f;

        private readonly Dictionary<(TipoEdificio Tipo, int Isolato, int Lotto), GameObject> _fantasmi =
            new Dictionary<(TipoEdificio, int, int), GameObject>();
        private GameObject _fantasmaAcceso;

        /// <summary>Il materiale trasparente (dalla scena). Senza, il fantasma non si mostra.</summary>
        public Material MaterialeFantasma { get; set; }

        /// <summary>Mostra l'edificio in trasparenza nel lotto (null: nessuno). Si chiama ogni fotogramma, costa poco.</summary>
        public void Fantasma(int isolato, int lotto, TipoEdificio? tipo, bool piccolo = false)
        {
            GameObject voluto = null;
            if (tipo.HasValue && MaterialeFantasma != null && _partita != null)
            {
                var chiave = (tipo.Value, isolato, lotto);
                if (!_fantasmi.TryGetValue(chiave, out voluto))
                {
                    voluto = CreaFantasma(isolato, lotto, tipo.Value);
                    _fantasmi[chiave] = voluto;
                }
            }

            // T70: col legno, la forma vera in trasparenza.
            bool stretto = piccolo && tipo.HasValue && tipo.Value != TipoEdificio.Clinica && EdificiSullaMappa.Caselle > 2;
            if (voluto != null && VuoleLegno)
            {
                Vector3 posto = voluto.transform.localPosition;
                if (!_fantasmiDiLegno.TryGetValue((tipo.Value, stretto), out voluto))
                    _fantasmiDiLegno[(tipo.Value, stretto)] = voluto = CreaFantasmaDiLegno(tipo.Value, stretto);
                voluto.transform.localPosition = posto;
            }

            if (voluto != null && EdificiSullaMappa.Caselle > 2)
            {
                // Fermento 1.0: il piccolo nella casella puntata, l'intero nella sua meta'.
                bool corto = piccolo && tipo.Value != TipoEdificio.Clinica;
                int larghezza = corto ? 1 : _partita.LarghezzaIntero;
                float scala = corto ? EdificiSullaMappa.ScalaPiccolo : 1f;
                float centro = EdificiSullaMappa.CentroDi(_partita.PartenzaDa(lotto, larghezza), larghezza);
                float origine = tipo.Value == TipoEdificio.Parco ? centro - EdificiSullaMappa.CentroLotto(0) * scala : centro;
                voluto.transform.localPosition = CentroIsolato(isolato) + new Vector3(origine, AltezzaBlocco, 0f);
                voluto.transform.localScale = new Vector3(scala, 1f, 1f);
            }

            if (_fantasmaAcceso == voluto) return;
            if (_fantasmaAcceso != null) _fantasmaAcceso.SetActive(false);
            _fantasmaAcceso = voluto;
            if (voluto != null) voluto.SetActive(true);
        }

        private GameObject CreaFantasma(int isolato, int lotto, TipoEdificio tipo)
        {
            var radice = new GameObject($"Isolato {isolato}: {Frasi.NomeEdificio(tipo)} in trasparenza").transform;
            radice.SetParent(transform, false);
            if (tipo == TipoEdificio.Parco)
            {
                radice.localPosition = CentroIsolato(isolato) + Vector3.up * AltezzaBlocco
                                       + Vector3.right * EdificiSullaMappa.SpostamentoLotto(EdificiSullaMappa.MetaDi(lotto));
                foreach (ParcoSullaMappa.Pezzo pezzo in ParcoSullaMappa.Pronto)
                {
                    PrimitiveType forma = !pezzo.Tondo ? PrimitiveType.Cube
                        : pezzo.Forma == ParcoSullaMappa.Forma.Chioma ? PrimitiveType.Sphere : PrimitiveType.Cylinder;
                    PezzoFantasma(radice, forma, pezzo.X, pezzo.Z, pezzo.Largo, pezzo.Profondo, pezzo.Base, pezzo.Cima,
                        Esadecimale(ParcoSullaMappa.Colore(pezzo.Forma)));
                }
            }
            else
            {
                radice.localPosition = CentroIsolato(isolato) + new Vector3(EdificiSullaMappa.CentroLotto(EdificiSullaMappa.MetaDi(lotto)), AltezzaBlocco, 0f);
                foreach (EdificiSullaMappa.Pezzo pezzo in EdificiSullaMappa.Di(tipo, EdificiSullaMappa.Stato.Aperto))
                    PezzoFantasma(radice, pezzo.Tondo ? PrimitiveType.Cylinder : PrimitiveType.Cube, pezzo.X, pezzo.Z, pezzo.Largo,
                        pezzo.Profondo, pezzo.Base, pezzo.Cima, Esadecimale(pezzo.Colore));
            }

            radice.gameObject.SetActive(false);
            return radice.gameObject;
        }

        private void PezzoFantasma(Transform radice, PrimitiveType forma, float x, float z, float largo, float profondo, float @base, float cima,
            Color colore)
        {
            Renderer r = Crea(forma, "pezzo", MaterialeFantasma, radice, false);
            float alto = cima - @base;
            r.transform.localPosition = new Vector3(x, (@base + cima) / 2f, z);
            r.transform.localScale = new Vector3(largo, forma == PrimitiveType.Cylinder ? alto / 2f : alto, profondo);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            colore.a = TrasparenzaFantasma;
            Colora(r, colore);
        }

        private readonly Dictionary<(TipoEdificio Tipo, bool Piccolo), GameObject> _fantasmiDiLegno = new Dictionary<(TipoEdificio, bool), GameObject>();
        private Material[] _materialiFantasma;

        /// <summary>
        /// T70: l'edificio di legno intero, trasparente. Prima si disegna solo la profondita', poi il colore: si vede la
        /// faccia davanti e non tutte quelle dentro.
        /// </summary>
        private GameObject CreaFantasmaDiLegno(TipoEdificio tipo, bool piccolo)
        {
            if (_materialiFantasma == null)
            {
                Material fondo = Trasparente(MaterialeLegno), colore = Trasparente(MaterialeLegno);
                fondo.name = "Fantasma: profondita'";
                fondo.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
                fondo.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                fondo.SetFloat("_ZWrite", 1f);
                fondo.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 1;
                colore.name = "Fantasma: colore";
                colore.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.62f));
                _materialiFantasma = new[] { fondo, colore };
            }

            var radice = new GameObject($"{Frasi.NomeEdificio(tipo)} di legno in trasparenza");
            radice.transform.SetParent(transform, false);
            EdificioDiLegno e = tipo == TipoEdificio.Parco ? EdificiDiLegno.DelParco(false)
                : EdificiDiLegno.DelTipo(tipo, piccolo, false) ?? EdificiDiLegno.Intagliato(tipo, piccolo, false);
            foreach (Forma f in new[] { e.Basso, e.Alto })
            {
                if (f == null) continue;
                Transform t = PezzoIntagliato("forma", radice.transform, MeshDiLegno(f, "Fantasma"), false);
                t.GetComponent<MeshRenderer>().sharedMaterials = _materialiFantasma;
                t.localPosition = new Vector3(0f, 0f, e.Z);
                t.localScale = new Vector3(piccolo && e.GiaStretto ? 1f / EdificiSullaMappa.ScalaPiccolo : 1f, 1f, 1f);
            }

            radice.SetActive(false);
            return radice;
        }

        private void SvuotaFantasma()
        {
            _fantasmiDiLegno.Clear();
            _fantasmi.Clear(); // gli oggetti spariscono con gli altri figli della mappa
            _fantasmaAcceso = null;
        }
    }
}
