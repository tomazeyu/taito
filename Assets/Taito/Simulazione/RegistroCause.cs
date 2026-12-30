using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>Le tre grandezze di un abitante verso una fazione (§1.3).</summary>
    public enum Grandezza
    {
        Sostegno,
        Paura,
        Rancore
    }

    /// <summary>Perche' una grandezza e' cambiata.</summary>
    public enum Causa
    {
        /// <summary>Almeno due conoscenti seguono la fazione (§2.1).</summary>
        Contagio,

        /// <summary>Nessun conoscente segue la fazione (§2.1).</summary>
        NessunConoscenteCheSegue,

        /// <summary>E' cresciuto il sostegno verso l'altro attivista (§4.3).</summary>
        IdeeInConcorrenza,

        /// <summary>La fazione non ha uomini nell'isolato (§2.2).</summary>
        NessunUomoNellIsolato,

        /// <summary>Uomini della fazione nell'isolato (§3.3, B2).</summary>
        Presidio,

        /// <summary>Paga il pizzo (§3.3, B4).</summary>
        Pizzo,

        /// <summary>Il rancore scende verso il livello di fondo (V20).</summary>
        RancoreCheSiSmorza,

        /// <summary>L'isolato si e' ribellato (§5.2).</summary>
        Rivolta,

        // Azioni (§3.2, §3.3): la fazione della variazione dice chi riguarda, non sempre chi agisce.
        Parlare,
        Assemblea,
        Aiutare,

        /// <summary>A4: il militante ha parlato ai vicini, o un vicino ha riferito al rivale.</summary>
        ChiedereAUnMilitante,

        OrganizzareLaDifesa,
        Intimidire,
        PunizioneEsemplare,
        FareUnFavore,

        /// <summary>B3 su chi seguiva: il controllo toglie sostegno.</summary>
        CostoDelControllo,

        /// <summary>B5 in un isolato coeso.</summary>
        Contraccolpo,

        /// <summary>Scontro tra uomini (§3.4) o difesa respinta (A5).</summary>
        Scontro,

        // Eventi (§6).
        PizzoAlNegoziante,
        ChiudeLaFabbrica,

        /// <summary>V60: hai screditato l'attivista rivale (o sei stato scoperto a farlo).</summary>
        Screditare,

        /// <summary>Quartiere vivo: il giudizio della gente su chi tiene l'isolato (merito), su sostegno e fondo del rancore.</summary>
        Merito,

        /// <summary>Quartiere vivo, variante A: la voce del parco di un isolato vicino.</summary>
        VoceDelParco,

        /// <summary>Parte 3: la quota per la cassa comune (nessuna: sostegno; alta: limite e fondo del rancore).</summary>
        Quota,

        /// <summary>Parte 3: una richiesta degli abitanti esaudita, ignorata o promessa e mancata (e il suo limite).</summary>
        Richiesta,

        /// <summary>Parte 3: un edificio o un parco demolito.</summary>
        Demolire,

        /// <summary>Parte 3: il posto di polizia aperto.</summary>
        Polizia,

        /// <summary>Fermento 1c-1e: il lavoro (posto perso, fondo del rancore in officina e supermercato, crisi, sciopero).</summary>
        Lavoro,

        /// <summary>Fermento 1d: un negozio chiuso dal supermercato.</summary>
        Supermercato,

        /// <summary>Fermento 1g: rate del prestito saltate.</summary>
        Prestito,

        /// <summary>Fermento 2a: campo sportivo, covo.</summary>
        Edifici,

        /// <summary>Fermento 2b: un isolato illuminato e ripulito.</summary>
        Illuminare,

        /// <summary>Fermento 2c: una festa di quartiere.</summary>
        Festa,

        /// <summary>Fermento 2d: i volantini.</summary>
        Volantini,

        /// <summary>Fermento 2e: un collaboratore.</summary>
        Collaboratore,

        /// <summary>Fermento 2g: un uomo portato via, o l'imboscata.</summary>
        PortareVia,

        /// <summary>Fermento 4: una situazione (lotto conteso, blackout).</summary>
        Situazione,

        /// <summary>Fermento 4: un momento di una storia.</summary>
        Storia,

        /// <summary>Fermento 5c: l'assemblea dell'attivista rivale dove hai dipendenti.</summary>
        Sindacato,

        /// <summary>Rivale vivo 2.1: un sabotaggio nell'isolato.</summary>
        Sabotaggio,

        /// <summary>Rivale vivo 3: il tuo informatore e' stato scoperto.</summary>
        Informatore,

        /// <summary>Rivale vivo 4c: una tregua rotta.</summary>
        Tradimento,

        /// <summary>Rivale vivo 4a.2: l'isolato e' stato ceduto in uno scambio.</summary>
        Scambio,

        /// <summary>Rivale vivo 6: l'opera del quartiere ha aperto.</summary>
        Opera,

        /// <summary>T61: un militante con un incarico ha parlato (o ha preso paura dove il rivale ha uomini).</summary>
        Incarico,

        /// <summary>T71: il rivale non c'e' piu' e il quartiere e' quasi tutto tuo: l'isolato si unisce da solo.</summary>
        SiUnisce,

        /// <summary>T71: un traguardo raggiunto (7 isolati).</summary>
        Traguardo
    }

    /// <summary>Una riga di "perche' e' cambiata" (§1.3).</summary>
    public sealed record Variazione(
        int Settimana,
        int IdAbitante,
        IdFazione Fazione,
        Grandezza Grandezza,
        Causa Causa,
        double Quantita,
        /* Conoscente che ha pesato di piu' (solo per il contagio). */
        int? IdOrigine);

    /// <summary>Storia di tutte le variazioni di sostegno, paura e rancore, abitante per abitante.</summary>
    public sealed class RegistroCause
    {
        private readonly List<Variazione>[] _perAbitante;

        internal RegistroCause(int abitanti)
        {
            _perAbitante = new List<Variazione>[abitanti];
            for (int i = 0; i < abitanti; i++)
                _perAbitante[i] = new List<Variazione>();
        }

        /// <summary>Variazioni di un abitante, dalla piu' vecchia alla piu' recente.</summary>
        public IReadOnlyList<Variazione> Di(int idAbitante) => _perAbitante[idAbitante];

        internal void Aggiungi(Variazione variazione) => _perAbitante[variazione.IdAbitante].Add(variazione);

        /// <summary>Una copia indipendente, per l'anteprima delle azioni (T29): le righe sono immutabili.</summary>
        internal RegistroCause Copia()
        {
            var copia = new RegistroCause(_perAbitante.Length);
            for (int i = 0; i < _perAbitante.Length; i++) copia._perAbitante[i].AddRange(_perAbitante[i]);
            return copia;
        }
    }
}
