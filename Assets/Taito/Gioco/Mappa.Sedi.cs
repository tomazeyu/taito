using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// La bandierina della sede (T23): nell'isolato di partenza di ogni fazione in scena, da dove partono gli archi
    /// delle azioni dirette. Sta su un angolo del marciapiede, fuori dalla staccionata, sul lato in fondo (dove non ci
    /// sono persone) e di lato rispetto a chi guarda: cambia angolo con la vista, come la targa. Misurato nelle 4 viste:
    /// la stoffa non cade mai sotto una targa ne' sopra una persona. Nessun collider: non prende i clic.
    /// [inventata per il gioco]
    /// </summary>
    public sealed partial class Mappa
    {
        /// <summary>Altezza dell'asta sopra il marciapiede, distanza dell'asta dal centro (fuori dalla staccionata).</summary>
        public const float AltezzaAsta = 1.1f;
        public const float DistanzaAsta = LatoBlocco / 2f - 0.03f;

        /// <summary>La stoffa: larga e alta, in cima all'asta, verso il davanti lungo il lato.</summary>
        public const float LarghezzaStoffa = 0.5f;
        public const float AltezzaStoffa = 0.32f;

        private static readonly Color Asta = new Color(0.16f, 0.14f, 0.12f);

        private readonly Transform[] _sedi = new Transform[2];
        private readonly Renderer[] _stoffe = new Renderer[2];

        private void CostruisciSedi(Material materiale)
        {
            foreach (IdFazione fazione in new[] { IdFazione.Giocatore, IdFazione.Rivale })
            {
                var sede = new GameObject($"Sede {fazione}").transform;
                sede.SetParent(transform, false);

                Renderer asta = Crea(PrimitiveType.Cube, "Asta", materiale, sede, false);
                asta.transform.localScale = new Vector3(0.04f, AltezzaAsta, 0.04f);
                asta.transform.localPosition = Vector3.up * (AltezzaAsta / 2f);
                Colora(asta, Asta);

                Renderer stoffa = Crea(PrimitiveType.Cube, "Stoffa", materiale, sede, false);
                stoffa.transform.localScale = new Vector3(0.03f, AltezzaStoffa, LarghezzaStoffa);
                Colora(stoffa, fazione == IdFazione.Giocatore ? Colori.TuSeguaci : Colori.RivaleSeguaci);

                _sedi[(int)fazione] = sede;
                _stoffe[(int)fazione] = stoffa;
            }

            MettiSedi();
        }

        /// <summary>L'angolo della sede per chi guarda da <paramref name="versoLaTelecamera"/>: in fondo (+z), di lato.</summary>
        public static Vector3 AngoloSede(Vector3 versoLaTelecamera)
        {
            float sx = versoLaTelecamera.x >= 0 ? 1f : -1f, sz = versoLaTelecamera.z >= 0 ? 1f : -1f;
            // L'angolo piu' vicino e' (sx, sz): quello della targa. Di lato in fondo: (sx, +) se si guarda da -z, (-sx, +) se da +z.
            float x = sz < 0 ? sx : -sx;
            return new Vector3(x * DistanzaAsta, AltezzaMarciapiede, DistanzaAsta);
        }

        /// <summary>Il piede dell'asta, a terra: l'ombra degli archi che partono dalla sede (T26).</summary>
        public Vector3 PiedeDellaSede(IdFazione fazione)
        {
            Transform sede = _sedi[(int)fazione];
            return sede != null ? sede.position : Vector3.zero;
        }

        /// <summary>Dove l'arco di un'azione diretta comincia: in cima all'asta, sopra la stoffa che resta scoperta.</summary>
        public Vector3 PuntaDellaSede(IdFazione fazione)
        {
            Transform sede = _sedi[(int)fazione];
            return sede != null ? sede.position + Vector3.up * (AltezzaAsta + 0.04f) : Vector3.zero;
        }

        /// <summary>
        /// I quattro punti che chiudono la bandierina (piede, cima, punta della stoffa in alto e in basso), nel mondo;
        /// false se la sede non e' in scena. Per i fumetti, che non ci vanno sopra (T25).
        /// </summary>
        public bool PuntiDellaSede(IdFazione fazione, Vector3[] punti)
        {
            Transform sede = _sedi[(int)fazione];
            if (sede == null || !sede.gameObject.activeInHierarchy) return false;
            punti[0] = sede.TransformPoint(Vector3.zero);
            punti[1] = sede.TransformPoint(new Vector3(0f, AltezzaAsta, 0f));
            punti[2] = sede.TransformPoint(new Vector3(0f, AltezzaAsta, -LarghezzaStoffa));
            punti[3] = sede.TransformPoint(new Vector3(0f, AltezzaAsta - AltezzaStoffa, -LarghezzaStoffa));
            return true;
        }

        private void MettiSedi()
        {
            if (_partita == null || _sedi[0] == null) return;
            Camera camera = Camera.main;
            Vector3 verso = camera != null ? -camera.transform.forward : new Vector3(-1f, 0f, -1f);
            Vector3 angolo = AngoloSede(verso);
            foreach (IdFazione fazione in new[] { IdFazione.Giocatore, IdFazione.Rivale })
            {
                Fazione f = _partita.Fazione(fazione);
                Transform sede = _sedi[(int)fazione];
                bool attiva = f.InScena;
                if (sede.gameObject.activeSelf != attiva) sede.gameObject.SetActive(attiva);
                if (!attiva) continue;

                sede.localPosition = CentroIsolato(f.IsolatoDiPartenza) + angolo;
                // La stoffa va verso il davanti (-z), lungo il lato, sopra il marciapiede.
                _stoffe[(int)fazione].transform.localPosition =
                    new Vector3(0f, AltezzaAsta - AltezzaStoffa / 2f, -LarghezzaStoffa / 2f);
            }
        }
    }
}
