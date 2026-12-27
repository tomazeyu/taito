namespace Taito.Simulazione
{
    /// <summary>Fermento 2e: che cosa fa un collaboratore ogni settimana.</summary>
    public enum OrdineCollaboratore
    {
        /// <summary>Parla con 2 persone a settimana, con meta' effetto.</summary>
        Convincere,

        /// <summary>Paura del rivale in meno li'; li' l'intimidazione fa meta' effetto.</summary>
        Difendere,

        /// <summary>Ogni 2 settimane un aiuto da 20 crediti a chi e' piu' vicino a seguirti.</summary>
        Aiutare
    }

    /// <summary>
    /// Fermento 2e: una persona a cui hai affidato il suo isolato. Non usa il tuo tempo; costa crediti ogni settimana.
    /// [inventata per il gioco]
    /// </summary>
    public sealed class Collaboratore
    {
        internal Collaboratore(IdFazione di, int abitante, int isolato, OrdineCollaboratore ordine, int da)
        {
            Di = di;
            Abitante = abitante;
            Isolato = isolato;
            Ordine = ordine;
            Da = da;
        }

        public IdFazione Di { get; }
        public int Abitante { get; }
        public int Isolato { get; }
        public OrdineCollaboratore Ordine { get; internal set; }

        /// <summary>La settimana in cui e' stato nominato.</summary>
        public int Da { get; }

        /// <summary>L'ultima settimana in cui ha aiutato qualcuno (0: mai).</summary>
        public int UltimoAiuto { get; internal set; }

        internal Collaboratore Copia() => new Collaboratore(Di, Abitante, Isolato, Ordine, Da) { UltimoAiuto = UltimoAiuto };
    }

    /// <summary>Fermento 2: che cosa e' successo durante lo scatto o con un'azione, per la cronaca.</summary>
    public enum TipoFattoLavori
    {
        /// <summary>Un legame nuovo dal centro sociale (Abitante e Altro).</summary>
        LegameDalCentro,
        /// <summary>Un legame nuovo dal campo sportivo, appena aperto.</summary>
        LegameDalCampo,
        /// <summary>Un legame nuovo da una festa.</summary>
        LegameDallaFesta,
        /// <summary>Un legame nuovo: due persone fatte incontrare.</summary>
        Incontro,
        /// <summary>Il collaboratore ha parlato con qualcuno (Abitante e' il collaboratore, Altro la persona).</summary>
        CollaboratoreHaParlato,
        /// <summary>Il collaboratore ha aiutato qualcuno.</summary>
        CollaboratoreHaAiutato,
        /// <summary>Il collaboratore ha tenuto lontana la paura (Quanti: persone).</summary>
        CollaboratoreHaDifeso,
        /// <summary>Il collaboratore non e' stato pagato: questa settimana non ha fatto niente.</summary>
        CollaboratoreNonPagato,
        /// <summary>L'incarico e' finito: non sta piu' con te.</summary>
        CollaboratoreLascia,
        /// <summary>Una festa (Quanti: chi e' venuto); Rovinata se la banda l'ha rovinata.</summary>
        Festa,
        /// <summary>Un uomo portato via alla banda: passa con te (Quanti 1) o lascia il quartiere (0).</summary>
        UomoPortatoVia,
        /// <summary>L'imboscata: perdi un uomo (Quanti 1) o la paura sale a chi ti segue (0).</summary>
        Imboscata,
        /// <summary>L'isolato illuminato torna come prima.</summary>
        LuciSpente
    }

    /// <summary>Fermento 2: un fatto per la cronaca. Abitante e Altro valgono -1 quando non servono.</summary>
    public sealed record FattoLavori(int Settimana, TipoFattoLavori Tipo, IdFazione Fazione, int Isolato, int Abitante = -1,
        int Altro = -1, int Quanti = 0, bool Rovinata = false);
}
