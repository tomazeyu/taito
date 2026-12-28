namespace Taito.Gioco
{
    /// <summary>
    /// Rivale vivo, parte 0: i tre riquadri negli angoli in basso della mappa (obiettivo guidato, legenda della vista,
    /// riquadro al passaggio) non si coprono. L'obiettivo sceglie il suo angolo (T48, per non coprire le targhe) e sta in
    /// fondo; la legenda va nell'angolo dell'altro lato; il riquadro sta sopra quello che c'e' nel suo angolo, a sinistra
    /// se il mouse non ci cade dentro, e cambia lato se li' non c'e' posto. C# puro, si puo' provare.
    /// </summary>
    public static class AngoliInBasso
    {
        public const float Margine = 12f, Spazio = 8f;

        /// <summary>Dove va un riquadro: il lato e la distanza del suo bordo basso dal fondo della zona.</summary>
        public readonly struct Posto
        {
            public Posto(bool aDestra, float basso)
            {
                ADestra = aDestra;
                Basso = basso;
            }

            public bool ADestra { get; }
            public float Basso { get; }
        }

        /// <summary>La legenda: nell'angolo che l'obiettivo lascia libero (a sinistra se non c'e').</summary>
        public static Posto Legenda(bool obiettivoVisibile, bool obiettivoADestra) =>
            new Posto(obiettivoVisibile && !obiettivoADestra, Margine);

        /// <summary>
        /// Il riquadro al passaggio, alto <paramref name="altezza"/> e largo <paramref name="larghezza"/>, nella zona
        /// <paramref name="zonaLarga"/> x <paramref name="zonaAlta"/>; il mouse in (<paramref name="mouseX"/>,
        /// <paramref name="mouseDalBasso"/>) dalla sinistra e dal fondo della zona; <paramref name="pilaSinistra"/> e
        /// <paramref name="pilaDestra"/>: quanto e' gia' occupato in ogni angolo, dal fondo (0: libero).
        /// </summary>
        public static Posto Riquadro(float larghezza, float altezza, float zonaLarga, float zonaAlta, float mouseX, float mouseDalBasso,
            float pilaSinistra, float pilaDestra, float scarto)
        {
            float BassoIn(float pila) => pila > 0f ? pila + Spazio : Margine;
            bool Ci(float pila) => BassoIn(pila) + altezza <= zonaAlta - Margine;

            bool SottoIlMouse(bool aDestra, float pila)
            {
                float x = aDestra ? zonaLarga - Margine - larghezza : Margine, basso = BassoIn(pila);
                return mouseX >= x - scarto && mouseX <= x + larghezza + scarto
                       && mouseDalBasso >= basso - scarto && mouseDalBasso <= basso + altezza + scarto;
            }

            bool destra = SottoIlMouse(false, pilaSinistra) || !Ci(pilaSinistra) && Ci(pilaDestra);
            if (destra && SottoIlMouse(true, pilaDestra) && !SottoIlMouse(false, pilaSinistra)) destra = false;
            return new Posto(destra, BassoIn(destra ? pilaDestra : pilaSinistra));
        }

        /// <summary>Quanto occupa un riquadro in fondo a un angolo: il margine piu' la sua altezza (0 se non c'e').</summary>
        public static float Pila(bool visibile, float altezza) => visibile && altezza > 0f ? Margine + altezza : 0f;
    }
}
