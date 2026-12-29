using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>T58: il pannello del rivale piu' corto. Le ultime mosse in breve, il temperamento in una parola, il piano dell'informatore in una riga.</summary>
    public static partial class Frasi
    {
        public const string TitoloUltimeMosseBreve = "Ultime mosse";

        /// <summary>"8 · 3 intimiditi, isolato 4"; la frase intera e il motivo vanno nel riquadro al passaggio (<see cref="MossaPerIntero"/>).</summary>
        public static string MossaBreve(MosseVisibili.Mossa m)
        {
            string dove = m.Isolato.HasValue ? $", isolato {m.Isolato.Value}" : "";
            string cosa;
            switch (m.Tipo)
            {
                case TipoAzione.Presidiare:
                    if (!m.Isolato.HasValue) return $"{m.Settimana} · {Uomini(m.Quanti)} ritirati";
                    cosa = m.Da.HasValue && m.Da.Value != Azione.NonAssegnati // T60: gli uomini nuovi non vengono "dal -1"
                        ? $"{Uomini(m.Quanti)} dal {m.Da.Value} al {m.Isolato.Value}"
                        : $"{(m.Quanti == 1 ? "1 uomo nuovo" : $"{m.Quanti} uomini nuovi")} nel {m.Isolato.Value}";
                    return $"{m.Settimana} · {cosa}";
                case TipoAzione.Intimidire: cosa = m.Quanti == 1 ? "1 intimidito" : $"{m.Quanti} intimiditi"; break;
                case TipoAzione.PunizioneEsemplare: cosa = "punizione esemplare"; break;
                case TipoAzione.ChiedereIlPizzo: cosa = "pizzo"; break;
                case TipoAzione.FareUnFavore: cosa = m.Quanti == 1 ? "1 favore" : $"{m.Quanti} favori"; break;
                case TipoAzione.Reclutare: cosa = m.Quanti == 1 ? "1 uomo reclutato" : $"{m.Quanti} uomini reclutati"; break;
                case TipoAzione.Parlare: cosa = $"ha parlato con {Persone(m.Quanti)}"; break;
                case TipoAzione.Aiutare: cosa = $"ha aiutato {Persone(m.Quanti)}"; break;
                case TipoAzione.Assemblea: cosa = "assemblea"; break;
                case TipoAzione.FestaDiQuartiere: cosa = "festa"; break;
                case TipoAzione.Volantini: cosa = "volantini"; break;
                case TipoAzione.Assumere: cosa = m.Quanti == 1 ? "1 assunto" : $"{m.Quanti} assunti"; break;
                case TipoAzione.Sabotare: cosa = "sabotaggio"; break;
                case TipoAzione.ApriBancarella: cosa = "bancarella aperta"; break;
                case TipoAzione.ApriBottega: cosa = "bottega aperta"; break;
                case TipoAzione.ComprareNegozio: cosa = "negozio comprato"; break;
                case TipoAzione.IngrandireAttivita: cosa = "attività ingrandita"; break;
                case TipoAzione.Rinforzi: cosa = "rinforzi"; break;
                case TipoAzione.Copertura: cosa = "copertura"; break;
                case TipoAzione.ChiedereAUnMilitante: cosa = "chiede ai vicini"; break;
                case TipoAzione.OrganizzareLaDifesa: cosa = "difesa"; break;
                case TipoAzione.Denunciare: cosa = "denuncia"; break;
                case TipoAzione.CorrompereLaPolizia: cosa = "polizia corrotta"; break;
                case TipoAzione.NominareCollaboratore: cosa = "collaboratore nuovo"; break;
                case TipoAzione.PortareViaUnUomo: cosa = "uomo portato via"; break;
                default:
                    TipoEdificio edificio = Partita.EdificioDi(m.Tipo);
                    cosa = MosseVisibili.Cantiere(m.Tipo) ? $"{(EdificioFemminile(edificio) ? "nuova" : "nuovo")} {NomeEdificio(edificio).ToLowerInvariant()}"
                        : NomeAzione(m.Tipo).ToLowerInvariant();
                    break;
            }

            return $"{m.Settimana} · {cosa}{dove}";
        }

        /// <summary>Il riquadro al passaggio su una delle ultime mosse: la frase della cronaca, con il motivo.</summary>
        public static string MossaPerIntero(Partita p, MosseVisibili.Mossa m) => $"Settimana {m.Settimana}: {MosseVisibili.Frase(p, m)}";

        /// <summary>"Temperamento: calcolatore", o "ancora ignoto"; la spiegazione al passaggio.</summary>
        public static string TemperamentoBreve(Partita p, bool noto)
        {
            if (!noto) return "Temperamento: ancora ignoto";
            switch (p.TemperamentoRivale)
            {
                case Simulazione.Temperamento.Prudente: return "Temperamento: prudente";
                case Simulazione.Temperamento.Impulsivo: return "Temperamento: impulsivo";
                default: return "Temperamento: calcolatore";
            }
        }

        /// <summary>Il piano detto dall'informatore, in una riga cliccabile: "Informatore: vuole prendere l'isolato 4 dalla settimana 7".</summary>
        public static string PianoInBreve(PianoRivale piano) =>
            $"Informatore: vuole {CheCosaVuole(piano.Tipo)} l'isolato {piano.Isolato} dalla settimana {piano.DallaSettimana}";
    }
}
