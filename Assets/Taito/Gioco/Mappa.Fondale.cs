using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// Il fondale della mappa (T22): strade calde con la linea tratteggiata, bordo con gli alberi, sfondo verde petrolio
    /// sfumato. Solo forme semplici fatte dal codice, senza collider: non prendono il clic.
    /// </summary>
    public sealed partial class Mappa
    {
        /// <summary>Il bordo intorno alle strade, dove stanno gli alberi.</summary>
        public const float LarghezzaBordo = 1.6f;

        /// <summary>Gli alberi: al massimo alti cosi', sul bordo esterno, perche' non coprano le persone.</summary>
        public const float AltezzaAlberi = 0.7f;

        public const float LunghezzaTrattino = 0.32f;
        public const float LarghezzaTrattino = 0.05f;

        /// <summary>Lo sfondo: un piano largo sotto la mappa, che riempie la vista anche con lo zoom piu' lontano.</summary>
        public const float LatoSfondo = 160f;

        /// <summary>Solo estetica: dove stanno gli alberi non dipende dalla partita.</summary>
        private const int SemeAlberi = 7;

        private static readonly int MappaBase = Shader.PropertyToID("_BaseMap");
        private Texture2D _sfumatura;

        private void CostruisciFondale(Material materiale)
        {
            float strade = 2f * (MezzaMappa + Strada);
            Renderer terreno = Crea(PrimitiveType.Cube, "Strade", materiale, transform, false);
            terreno.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            terreno.transform.localScale = new Vector3(strade, 0.1f, strade);
            Colora(terreno, Colori.Strade);
            _fondaleDiOggi.Add(terreno);

            float bordo = strade + 2f * LarghezzaBordo;
            Renderer prato = Crea(PrimitiveType.Cube, "Bordo", materiale, transform, false);
            prato.transform.localPosition = new Vector3(0f, -0.07f, 0f);
            prato.transform.localScale = new Vector3(bordo, 0.1f, bordo);
            Colora(prato, Colori.Bordo);
            _fondaleDiOggi.Add(prato);

            Renderer sfondo = Crea(PrimitiveType.Quad, "Sfondo", materiale, transform, false);
            sfondo.transform.localPosition = new Vector3(0f, -0.2f, 0f);
            sfondo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            sfondo.transform.localScale = new Vector3(LatoSfondo, LatoSfondo, 1f);
            sfondo.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _fondaleDiOggi.Add(sfondo);
            if (_sfumatura == null) _sfumatura = FormeMappa.Sfumatura(Colori.SfondoCentro, Colori.SfondoBordo);
            sfondo.GetPropertyBlock(_proprieta);
            _proprieta.SetColor(ColoreBase, Color.white);
            _proprieta.SetTexture(MappaBase, _sfumatura);
            sfondo.SetPropertyBlock(_proprieta);
            _proprieta.Clear();

            Trattini(materiale);
            Alberi(materiale);
        }

        /// <summary>La linea tratteggiata in mezzo a ogni strada, anche quelle intorno; niente trattini negli incroci.</summary>
        private void Trattini(Material materiale)
        {
            var trattini = new FormeMappa.Scatole();
            float fine = MezzaMappa + Strada;
            var linee = new float[Rete.Lato + 1];
            for (int i = 0; i <= Rete.Lato; i++) linee[i] = -MezzaMappa - Strada / 2f + i * Passo;

            foreach (float linea in linee)
                for (float s = -fine + LunghezzaTrattino; s < fine - LunghezzaTrattino; s += 2f * LunghezzaTrattino)
                {
                    float centro = s + LunghezzaTrattino / 2f;
                    bool incrocio = false;
                    foreach (float altra in linee)
                        if (Mathf.Abs(centro - altra) < Strada / 2f + LunghezzaTrattino / 2f) incrocio = true;
                    if (incrocio) continue;
                    trattini.Piano(new Vector3(linea, 0.004f, centro), LarghezzaTrattino, LunghezzaTrattino);
                    trattini.Piano(new Vector3(centro, 0.004f, linea), LunghezzaTrattino, LarghezzaTrattino);
                }

            Renderer r = Forma("Strade: trattini", trattini.Forma("Trattini"), materiale, transform);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Colora(r, Colori.LineaStrada);
            _fondaleDiOggi.Add(r);
        }

        /// <summary>Alberi bassi lungo il bordo esterno, a distanze un po' diverse; qualcuno manca.</summary>
        private void Alberi(Material materiale)
        {
            var caso = new System.Random(SemeAlberi);
            float giro = MezzaMappa + Strada + LarghezzaBordo / 2f;
            const float passo = 1.15f;
            int perLato = Mathf.RoundToInt(2f * giro / passo);
            for (int lato = 0; lato < 4; lato++)
                for (int i = 0; i < perLato; i++)
                {
                    if (caso.NextDouble() < 0.3) continue;
                    float lungo = -giro + 2f * giro * i / perLato + (float)(caso.NextDouble() - 0.5) * 0.4f;
                    float fuori = giro + (float)(caso.NextDouble() - 0.5) * 0.5f;
                    Vector3 dove = lato == 0 ? new Vector3(lungo, 0f, fuori)
                        : lato == 1 ? new Vector3(-lungo, 0f, -fuori)
                        : lato == 2 ? new Vector3(fuori, 0f, -lungo)
                        : new Vector3(-fuori, 0f, lungo);
                    float scala = 0.8f + (float)caso.NextDouble() * 0.2f;
                    Albero(materiale, dove, scala);
                }
        }

        private void Albero(Material materiale, Vector3 dove, float scala)
        {
            float tronco = 0.24f * scala, chioma = 0.46f * scala;
            Renderer t = Crea(PrimitiveType.Cylinder, "Albero: tronco", materiale, transform, false);
            t.transform.localPosition = dove + Vector3.up * (tronco / 2f);
            t.transform.localScale = new Vector3(0.08f * scala, tronco / 2f, 0.08f * scala);
            Colora(t, Colori.Tronco);
            _fondaleDiOggi.Add(t);

            Renderer c = Crea(PrimitiveType.Sphere, "Albero: chioma", materiale, transform, false);
            c.transform.localPosition = dove + Vector3.up * Mathf.Min(tronco + chioma / 2f, AltezzaAlberi - chioma / 2f);
            c.transform.localScale = Vector3.one * chioma;
            Colora(c, Colori.Chioma);
            _fondaleDiOggi.Add(c);
        }
    }
}
