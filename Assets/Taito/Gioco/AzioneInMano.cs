using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    public enum StatoMano
    {
        /// <summary>Nessuna azione in mano: il clic seleziona.</summary>
        Vuota,

        /// <summary>Ci sono bersagli validi: il clic fa l'azione.</summary>
        Attiva,

        /// <summary>Nessun bersaglio solo perche' manca tempo, denaro o uomini liberi: torna attiva da sola.</summary>
        InAttesa
    }

    /// <summary>
    /// Che cosa fare dopo un clic sulla mappa con un'azione in mano. Se <see cref="Azione"/> c'e', va eseguita
    /// con Avvio.Esegui (cosi' finisce nel registro); se c'e' un <see cref="Motivo"/>, si mostra sopra il bersaglio.
    /// </summary>
    /// <param name="PrimaScelta">Fermento 2f: il clic ha scelto la prima persona di Far incontrare; ora si sceglie la seconda.</param>
    public sealed record ClicMano(Azione Azione, MotivoRifiuto Motivo, bool SuAbitante, int Id, bool Ignorato, bool PrimaScelta = false);

    /// <summary>
    /// L'azione in mano (T19): si prende con il pulsante o il tasto, poi si clicca il bersaglio; resta in mano dopo l'uso.
    /// C# puro. Bersagli e motivi vengono solo da <see cref="Partita.PuoFare"/>, tramite <see cref="ElencoAzioni"/>.
    /// Un clic non valido non chiama Esegui: la partita non cambia (Esegui segnerebbe anche il rifiuto).
    /// </summary>
    public sealed class AzioneInMano
    {
        /// <summary>Un secondo clic sullo stesso bersaglio entro questo tempo non ripete l'azione (valore da provare).</summary>
        public const double SecondiStessoBersaglio = 0.3;

        private int _ultimoId = -1;
        private double _ultimoClic = double.NegativeInfinity;

        public TipoAzione? Tipo { get; private set; }

        /// <summary>Fermento 2f: la prima persona scelta per Far incontrare (null finche' non c'e').</summary>
        public int? Prima { get; private set; }

        /// <summary>Cresce quando si prende o si posa un'azione.</summary>
        public int Versione { get; private set; }

        /// <summary>
        /// Prende l'azione. Lo stesso pulsante o tasto la posa. Non si prende se il pulsante e' spento
        /// o se l'azione non ha bersaglio (Reclutare, Comprare il silenzio: si fanno subito).
        /// </summary>
        /// <returns>Vero se adesso l'azione e' in mano.</returns>
        public bool Prendi(Partita partita, TipoAzione tipo)
        {
            if (Tipo == tipo)
            {
                Posa();
                return false;
            }

            if (ElencoAzioni.SenzaBersaglioDa(tipo) || ElencoAzioni.MotivoDelPulsante(partita, tipo) != MotivoRifiuto.Nessuno)
                return false;

            Cambia(tipo);
            return true;
        }

        public void Posa()
        {
            if (Tipo.HasValue) Cambia(null);
        }

        private void Cambia(TipoAzione? tipo)
        {
            Tipo = tipo;
            Prima = null;
            Versione++;
            _ultimoId = -1;
            _ultimoClic = double.NegativeInfinity;
        }

        /// <summary>
        /// Attiva o in attesa. In attesa, <paramref name="motivo"/> dice che cosa manca: prima il tempo,
        /// poi i crediti, poi gli uomini liberi.
        /// </summary>
        public StatoMano Stato(Partita partita, out MotivoRifiuto motivo) => Stato(partita, out motivo, null);

        /// <summary>Come <see cref="Stato(Partita, out MotivoRifiuto)"/>; in piu' riempie <paramref name="bersagli"/> con i validi.</summary>
        public StatoMano Stato(Partita partita, out MotivoRifiuto motivo, List<int> bersagli)
        {
            motivo = MotivoRifiuto.Nessuno;
            bersagli?.Clear();
            if (!Tipo.HasValue) return StatoMano.Vuota;

            TipoAzione tipo = Tipo.Value;
            bool risorsa = false;
            MotivoRifiuto manca = MotivoRifiuto.Nessuno;
            foreach ((int id, MotivoRifiuto m) in Candidati(partita, tipo))
            {
                if (m == MotivoRifiuto.Nessuno)
                {
                    if (bersagli == null) return StatoMano.Attiva;
                    bersagli.Add(id);
                    continue;
                }

                if (!ElencoAzioni.MancaUnaRisorsa(tipo, m)) continue;
                risorsa = true;
                if (manca == MotivoRifiuto.Nessuno || m < manca) manca = m;
            }

            if (bersagli != null && bersagli.Count > 0) return StatoMano.Attiva;
            motivo = manca;
            return risorsa ? StatoMano.InAttesa : StatoMano.Vuota;
        }

        /// <summary>Con la prima persona di Far incontrare scelta, i candidati sono le seconde.</summary>
        private IEnumerable<(int, MotivoRifiuto)> Candidati(Partita partita, TipoAzione tipo)
        {
            if (!Prima.HasValue || !ElencoAzioni.DueBersagliDa(tipo)) return ElencoAzioni.Candidati(partita, tipo);
            var seconde = new List<(int, MotivoRifiuto)>();
            foreach (Abitante b in partita.Quartiere.Abitanti)
                if (b.Id != Prima.Value) seconde.Add((b.Id, partita.PuoFare(ElencoAzioni.Incontro(Prima.Value, b.Id))));
            return seconde;
        }

        /// <summary>Fermento 2f: dalla scheda, Far incontrare con la prima persona gia' scelta.</summary>
        public bool PrendiConPrima(Partita partita, int prima)
        {
            const TipoAzione tipo = TipoAzione.FarIncontrare;
            if (ElencoAzioni.PrimaPersona(partita, prima) != MotivoRifiuto.Nessuno) return false;
            Cambia(tipo);
            Prima = prima;
            return true;
        }

        /// <summary>Fermento 2f: torna alla scelta della prima persona.</summary>
        public void TogliPrima()
        {
            if (!Prima.HasValue) return;
            Prima = null;
            Versione++;
        }

        /// <summary>
        /// Da chiamare quando la partita cambia. Si posa da sola se si apre un evento, se la partita finisce
        /// o se non restano bersagli per un motivo diverso da tempo, crediti o uomini liberi.
        /// </summary>
        /// <returns>Vero se l'ha posata.</returns>
        public bool Controlla(Partita partita)
        {
            if (!Tipo.HasValue) return false;
            bool posa = partita.EventoInAttesa != null || partita.Esito != EsitoPartita.InCorso;
            if (!posa && Prima.HasValue && Stato(partita, out _) == StatoMano.Vuota) TogliPrima(); // la prima non va piu' bene
            posa |= Stato(partita, out _) == StatoMano.Vuota;
            if (posa) Posa();
            return posa;
        }

        /// <summary>
        /// Un clic sulla mappa al tempo <paramref name="secondi"/>. Con un'azione sull'isolato il clic su una persona
        /// vale per il suo isolato; con un'azione sulla persona il clic su un blocco non fa niente.
        /// </summary>
        /// <returns>null se non c'e' niente da fare.</returns>
        public ClicMano Clic(Partita partita, int? abitante, int? isolato, double secondi)
        {
            if (!Tipo.HasValue) return null;
            TipoAzione tipo = Tipo.Value;

            bool suIsolato = ElencoAzioni.SuIsolatoDa(tipo);
            int? bersaglio = suIsolato
                ? isolato ?? (abitante.HasValue ? partita.Quartiere.Abitanti[abitante.Value].Isolato : (int?)null)
                : abitante;
            if (!bersaglio.HasValue) return null;
            int id = bersaglio.Value;

            if (id == _ultimoId && secondi - _ultimoClic < SecondiStessoBersaglio)
                return new ClicMano(null, MotivoRifiuto.Nessuno, !suIsolato, id, true);

            if (ElencoAzioni.DueBersagliDa(tipo))
            {
                if (!Prima.HasValue)
                {
                    MotivoRifiuto primo = ElencoAzioni.PrimaPersona(partita, id);
                    if (primo != MotivoRifiuto.Nessuno) return new ClicMano(null, primo, true, id, false);
                    Prima = id;
                    Versione++;
                    _ultimoId = id;
                    _ultimoClic = secondi;
                    return new ClicMano(null, MotivoRifiuto.Nessuno, true, id, false, PrimaScelta: true);
                }

                if (id == Prima.Value)
                {
                    TogliPrima();
                    return new ClicMano(null, MotivoRifiuto.Nessuno, true, id, true);
                }

                Azione incontro = ElencoAzioni.Incontro(Prima.Value, id);
                MotivoRifiuto m = partita.PuoFare(incontro);
                if (m != MotivoRifiuto.Nessuno) return new ClicMano(null, m, true, id, false);
                Prima = null;
                Versione++;
                _ultimoId = id;
                _ultimoClic = secondi;
                return new ClicMano(incontro, MotivoRifiuto.Nessuno, true, id, false);
            }

            Azione azione = ElencoAzioni.AzioneSu(partita, tipo, id);
            MotivoRifiuto motivo = partita.PuoFare(azione);
            if (motivo != MotivoRifiuto.Nessuno) return new ClicMano(null, motivo, !suIsolato, id, false);

            _ultimoId = id;
            _ultimoClic = secondi;
            return new ClicMano(azione, MotivoRifiuto.Nessuno, !suIsolato, id, false);
        }
    }
}
