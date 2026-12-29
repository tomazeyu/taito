using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Fermento, parte 6: obiettivi guidati, avvisi, grafici, salvataggio, suoni.</summary>
    public static partial class Frasi
    {
        // ------------------------------------------------------------------ 6a obiettivi

        public const string TitoloObiettivo = "Obiettivo";
        public const string SaltaObiettivo = "Salta";
        public const string SpegniObiettivi = "Basta obiettivi";
        public const string ObiettiviFiniti = "Obiettivi finiti: adesso il quartiere è tuo. Puoi riaccenderli dal menu.";

        public static string VoceObiettivi(bool accesi) => accesi ? "Obiettivi guidati: sì" : "Obiettivi guidati: no";

        public static string ContoObiettivi(int raggiunti, int proposti) => $"{raggiunti} di {proposti}";

        public static Obiettivo Obiettivo(IdObiettivo id, Partita p)
        {
            int perVincere = p.IsolatiDaTenere;
            switch (id)
            {
                case IdObiettivo.BilancioBancarella: // T63
                    return new Obiettivo(id, "Guarda il bilancio della tua bancarella.",
                        "Sei un negoziante: la bancarella ti dà crediti ogni settimana, e i crediti pagano tutto il resto.",
                        "Clic su Denaro nella barra in alto, oppure F9: la tua bancarella è tra le entrate.");
                case IdObiettivo.PresidioPartenza:
                    return new Obiettivo(id, $"Metti un uomo a presidio nell'isolato {p.Fazione(IdFazione.Giocatore).IsolatoDiPartenza}.",
                        "Vieni dalla strada: hai già due uomini. Uno nel tuo isolato fa paura al rivale e difende chi sta con te.",
                        "Clic sul tuo isolato: nella scheda, «Presidiare» (o «Tutte le azioni», gruppo Uomini, poi clic sull'isolato).", TipoAzione.Presidiare);
                case IdObiettivo.Parlare:
                    return new Obiettivo(id, "Parla con 3 persone.",
                        "Chi ti conosce può seguirti: è da qui che comincia tutto.",
                        "Tieni premuto il tasto sinistro e cerchia qualche persona, poi «Parlare» nel pannello a destra (o il tasto Z).", TipoAzione.Parlare);
                case IdObiettivo.VistaInfluenze:
                    return new Obiettivo(id, "Guarda la vista Influenze.",
                        "Mostra da dove è arrivato il sostegno: capisci che cosa ha funzionato.",
                        "Linguette sopra la mappa: «Influenze», oppure F4.");
                case IdObiettivo.Assemblea:
                    return new Obiettivo(id, "Fai un'assemblea.",
                        "Raduna chi ti segue e convince chi è vicino a loro: costa più tempo, ma tocca tante persone.",
                        "Clic su un isolato: nella scheda, «Assemblea» (o il tasto X, due volte).", TipoAzione.Assemblea);
                case IdObiettivo.Presidiare:
                    return new Obiettivo(id, "Metti un uomo a presidiare un isolato.",
                        "Un uomo in un isolato fa paura e difende chi si piega a te.",
                        "Clic su un isolato: nella scheda, «Presidiare» (o il tasto T, due volte).", TipoAzione.Presidiare);
                case IdObiettivo.PrimoIsolato:
                    return new Obiettivo(id, "Prendi il primo isolato.",
                        $"Un isolato è tuo a fine settimana quando almeno il {p.Parametri.PercentualeConquista}% sta con te. Per vincere te ne servono {perVincere}.",
                        "Guarda le targhe: il numero dice quanti stanno con te; clic sull'isolato per i dettagli.");
                case IdObiettivo.Costruire:
                    return new Obiettivo(id, "Costruisci qualcosa.",
                        "Un edificio cambia l'isolato per settimane: salute, coesione, sicurezza. Chi abita lì se ne ricorda.",
                        "Clic su un lotto libero di un tuo isolato: il menu si apre nella colonna di destra.");
                case IdObiettivo.Bilancio:
                    return new Obiettivo(id, "Apri il bilancio.",
                        "Entrate e uscite della settimana, isolato per isolato: non restare senza crediti.",
                        "Clic su Denaro nella barra in alto, oppure F9.");
                case IdObiettivo.Attivita:
                    return new Obiettivo(id, "Apri un'attività.",
                        "Una bancarella o una bottega rende crediti e dà lavoro: chi lavora per te conta per l'isolato.",
                        "«Tutte le azioni» (a destra, con niente scelto), gruppo Affari: «Bancarella» o «Bottega», poi clic su un isolato tuo o di nessuno.", TipoAzione.ApriBancarella);
                case IdObiettivo.Assumere:
                    return new Obiettivo(id, "Assumi qualcuno.",
                        "Chi lavora per te sta con te anche se non ti segue ancora.",
                        "Clic su una persona dell'isolato della tua attività: nella scheda, «Assumere» (o cerchia più persone e «Assumere» nel pannello).", TipoAzione.Assumere);
                case IdObiettivo.Grafici:
                    return new Obiettivo(id, "Guarda i grafici.",
                        "Isolati, crediti, sostegno e persone con te, settimana per settimana, tuoi e del rivale.",
                        "Pulsante «Grafici» nella barra in alto, oppure F10.");
                case IdObiettivo.Informatore: // rivale vivo 7
                    return new Obiettivo(id, $"Usa un informatore contro {IlRivale(p.Rivale)}.",
                        "Una persona che lo segue ti dice il suo piano vero: sulla mappa compare una freccia arancio sull'isolato.",
                        "Clic su una persona che segue il rivale: nella scheda, «Ascoltare».", TipoAzione.Ascoltare);
                case IdObiettivo.Tregua:
                    return new Obiettivo(id, "Proponi una tregua.",
                        "Per qualche settimana nessuno dei due agisce negli isolati dell'altro: tempo per rinforzarti dove sei debole.",
                        "Pannello del rivale, a destra: pulsante «Tratta», poi «Tregua».");
                case IdObiettivo.SetteIsolati: // T71
                    return new Obiettivo(id, $"Tieni {p.Parametri.IsolatiPerUnione} isolati.",
                        $"Se il rivale lascia il quartiere, da {p.Parametri.IsolatiPerUnione} in su gli altri isolati si uniscono da soli, uno a settimana.",
                        "Pannello del quartiere: le caselle segnate sono i traguardi, con un premio ciascuno.");
                case IdObiettivo.TuttoIlQuartiere:
                    return new Obiettivo(id, $"Tieni tutti e {perVincere} gli isolati.",
                        $"Per {p.Parametri.SettimanePerVittoria} settimane di fila, e il quartiere è tuo.",
                        "Togli isolati al rivale: se resta senza, dopo poche settimane se ne va.");
                default:
                    return new Obiettivo(id, "Tieni 3 isolati.",
                        p.Impostazioni.SenzaScadenza ? $"È il primo traguardo: {PremioTraguardo(3, p.Parametri)}. Per vincere servono tutti e {perVincere}."
                        : $"Sei a metà strada: con {perVincere} isolati tenuti per {p.Parametri.SettimanePerVittoria} settimane vinci.",
                        "Guarda gli avvisi in alto a sinistra: dicono quale isolato sta per scappare.");
            }
        }

        // ------------------------------------------------------------------ 6c grafici

        public const string PulsanteGrafici = "Grafici";
        public const string SpiegaGrafici = "Grafici (F10): isolati, crediti, sostegno e persone con te e con il rivale, settimana per settimana. La partita si ferma finché li guardi.";
        public const string TitoloGrafici = "La partita settimana per settimana";
        public const string GraficiVuoti = "I grafici cominciano dalla prima settimana chiusa.";
        public const string GraficoIsolati = "Isolati tenuti (giallo: quanti ne servono)";
        public const string GraficoCrediti = "Crediti";
        public const string GraficoSostegno = "Sostegno medio nel quartiere (0–100)";
        public const string GraficoPersone = "Persone con ciascuno (come le vedi)";
        public const string TitoloSegni = "Fatti grossi (i numeri sui grafici)";
        public const string TitoloElezioniSulGrafico = "Elezioni";

        public static string Segno(int numero, SegnoSulGrafico s) => $"{numero}. settimana {s.Settimana}: {s.Nome}";

        // ------------------------------------------------------------------ 6d salvare e riprendere

        public const string PulsanteSalvaEdEsci = "Salva ed esci";
        public const string SpiegaSalvaEdEsci = "La partita si salva da sola a ogni mossa e a ogni settimana. Torni al menu, dove «Riprendi» la riporta com'era.";
        public const string SalvataggioAssente = "Non c'è una partita salvata.";
        public const string SalvataggioFinito = "La partita salvata è finita.";
        public const string RiprendiNonSiPuo = "Riprendi (non si può)";

        public static string SalvataggioIlleggibile(string perche) => $"Il salvataggio non si legge ({perche}). Comincia una partita nuova.";

        public static string SalvataggioAltraVersione(string app) =>
            "La partita salvata viene da un'altra versione del gioco" + (string.IsNullOrEmpty(app) ? "" : $" ({app})")
            + ", con regole diverse: non si può riprendere uguale. Comincia una partita nuova.";

        public static string VoceRiprendi(SalvataggioLetto letto) =>
            $"Riprendi: settimana {letto.Settimana}, seme {letto.Impostazioni.Seme}";

        // ------------------------------------------------------------------ 6e suoni

        public const string VoceEffetti = "Effetti";
        public const string VoceMusica = "Musica";

        public static string VoceMuto(bool muto) => muto ? "Muto: sì" : "Muto: no";

        // ------------------------------------------------------------------ guida: seguire la partita e i tre modi di giocare

        public static readonly string[] GuidaSeguire =
        {
            "Obiettivo (in basso a sinistra): uno alla volta, ti dice che cosa provare, perché serve e dove cliccare. «Salta» passa al prossimo, «Basta obiettivi» li spegne; si riaccendono dal menu.",
            "Da guardare (in cima a sinistra): al massimo 5 avvisi su quello che aspetta te o sta per andare male. Clic: vai sul posto; la crocetta lo chiude.",
            "Grafici (F10): isolati, crediti, sostegno e persone, tuoi e del rivale, settimana per settimana; i numeri gialli sono gli eventi grossi.",
            "La partita si salva da sola a ogni mossa. «Salva ed esci» torna al menu; «Riprendi» la riporta com'era, anche a metà settimana.",
            "Suoni e musica: volume e muto nel menu."
        };

        /// <summary>Fermento 6: la pagina della guida per un modo di giocare (0 attivista, 1 con gli uomini, 2 imprenditore).</summary>
        public static List<(string Titolo, string[] Righe)> GuidaModo(int modo, Partita partita)
        {
            ParametriSimulazione p = partita.Parametri;
            string vincere = $"Vinci tenendo {(partita.Impostazioni.SenzaScadenza ? $"tutti e {partita.IsolatiDaTenere} gli" : p.IsolatiPerVittoria.ToString())} isolati per {p.SettimanePerVittoria} settimane: un isolato è tuo quando almeno il {p.PercentualeConquista}% sta con te.";
            switch (modo)
            {
                case 0:
                    return new List<(string, string[])>
                    {
                        ("L'idea", new[]
                        {
                            "Convinci le persone una per una: chi ti segue resta con te anche quando il rivale alza la voce.",
                            vincere
                        }),
                        ("Come si comincia", new[]
                        {
                            "Parlare con chi ti conosce già o con i vicini di chi ti segue: è l'azione che rende di più all'inizio.",
                            "Chiedere a un militante: chi ti segue convince i suoi conoscenti per te.",
                            "Assemblea dove hai già qualcuno: tante persone in una volta, se vengono."
                        }),
                        ("Quando cresci", new[]
                        {
                            "Costruisci con i vicini (ambulatorio, scuola, centro sociale, mensa): costano tempo e chi ti segue, non solo crediti, e l'isolato se ne ricorda.",
                            "Festa e volantini allargano la voce; un collaboratore lavora per te in un isolato.",
                            "Organizza la difesa dove la banda minaccia; denuncia quando hai un testimone."
                        }),
                        ("Attento a", new[]
                        {
                            "I crediti: l'attivista ne ha pochi, gli edifici costano anche ogni settimana.",
                            "Chi ha paura non dice che cosa pensa: gli incerti non si contano finché non si sbilanciano."
                        })
                    };
                case 1:
                    return new List<(string, string[])>
                    {
                        ("L'idea", new[]
                        {
                            "Fai paura e paghi favori: chi si piega a te conta per l'isolato come chi ti segue.",
                            vincere
                        }),
                        ("Gli uomini", new[]
                        {
                            $"Reclutare costa {Crediti(p.CostoUomo)} e ogni uomo vuole {Crediti(p.StipendioUomo)} a settimana.",
                            p.UominiLegatiAgliIsolati
                                ? $"Ne puoi avere al massimo {p.UominiBase}, più {p.UominiPerIsolato} per ogni isolato che tieni ({p.UominiPerIsolatoConCampo} dove c'è un campo sportivo, {p.UominiInPiuConCovo} in più con un covo). Se perdi isolati, oltre il limite ne perdi uno a settimana."
                                : "Ne puoi avere quanti ne paghi.",
                            "Presidiare: ogni settimana, chi vive lì ha più paura di te, per ogni uomo (meno dove c'è coesione)."
                        }),
                        ("Le azioni", new[]
                        {
                            "Intimidire e punizione esemplare: paura subito, ma anche rancore e sospetto.",
                            "Il pizzo: crediti ogni settimana da chi si piega a te.",
                            "Fare un favore toglie rancore e dà sostegno; comprare il silenzio abbassa il sospetto.",
                            "Il covo: più paura di te negli isolati accanto, ma anche più sospetto. Corrompere la polizia la tiene ferma per un po'."
                        }),
                        ("Attento a", new[]
                        {
                            "Il sospetto: se sale troppo arriva l'arresto.",
                            "Gli stipendi: se non li paghi un uomo se ne va, e può passare al rivale."
                        })
                    };
                default:
                    return new List<(string, string[])>
                    {
                        ("L'idea", new[]
                        {
                            "Dai lavoro: chi lavora per te sta con te e conta per l'isolato anche se non ti segue ancora.",
                            vincere
                        }),
                        ("Le attività", new[]
                        {
                            $"Commercio: bancarella, negozio, supermercato ({p.PostiSupermercato} posti, prende tutto il fondo e soffoca i negozi accanto).",
                            $"Artigianato: bottega, laboratorio, officina ({p.PostiOfficina} posti, mezzo fondo, sporca l'ambiente).",
                            "Si ingrandiscono dopo qualche settimana aperte; mentre crescono il livello di prima funziona."
                        }),
                        ("Le persone", new[]
                        {
                            "Assumi nello stesso isolato; officina e supermercato prendono anche clienti.",
                            "Chi lavora per te ma ha rancore può scioperare: paga, ascolta o manda un uomo.",
                            "Parlare resta utile: chi non lavora per te lo convinci solo così."
                        }),
                        ("Attento a", new[]
                        {
                            "La banda chiede il pizzo sulle tue attività nei suoi isolati; l'attivista rivale fa sindacato dove hai dipendenti; l'imprenditore te li strappa.",
                            "I prestiti aiutano a partire, ma se le uscite non si pagano per settimane arriva la bancarotta."
                        })
                    };
            }
        }

        // ------------------------------------------------------------------ 6b avvisi

        public const string TitoloAvvisi = "Da guardare";
        public const string ChiudiAvviso = "Chiudi questo avviso";

        public static string AvvisoCrediti(PrevisioneCrediti prev) =>
            $"Crediti: a fine settimana mancano {Crediti(MancanoPerGliStipendi(prev))} per gli stipendi.";

        public const string AvvisoUscite = "Crediti: a fine settimana non bastano per tutte le uscite. Guarda il bilancio (F9).";

        public static string AvvisoPericolo(Partita p, int isolato) =>
            $"Isolato {isolato}: vicino alla soglia, sotto il {p.Parametri.PercentualePerdita}% lo perdi.";

        public static string AvvisoRichiesta(Partita p, Richiesta r)
        {
            int resta = SettimanePerRispondere(p, r);
            return $"Isolato {r.Isolato}: chiedono {CheCosaChiedono(r.Voce)}, " + (resta == 1 ? "ultima settimana per rispondere." : $"{resta} settimane per rispondere.");
        }

        public static string AvvisoRotto(string nome, int isolato, bool sabotato = false) =>
            $"Isolato {isolato}: {nome} è {(sabotato ? "sabotato" : "bruciato")}. Si può riparare dalla scheda.";

        public static string AvvisoPosto(string nome, int isolato, int liberi) =>
            $"Isolato {isolato}: {nome} con {(liberi == 1 ? "un posto libero" : $"{liberi} posti liberi")}.";

        public static string AvvisoPronto(string nome, int isolato) => $"Isolato {isolato}: {nome} è pronto.";
    }
}
