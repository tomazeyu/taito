using System;
using System.Collections.Generic;

namespace Taito.Gioco
{
    /// <summary>
    /// I nomi degli abitanti: unici nella partita, ricavati da seme e id con un generatore solo estetico
    /// (non quello della simulazione, che resta intatto). Stesso seme, stessi nomi.
    /// I nomi richiesti ci sono sempre, se gli abitanti sono almeno tanti quanti loro.
    /// </summary>
    public static class Nomi
    {
        /// <summary>Sempre presenti in ogni partita.</summary>
        public static readonly string[] Richiesti =
        {
            "Gianni", "Già Gianni", "Jean Paul", "Jean Jean", "Jean Pier", "Marianna", "Martymart", "Margigia"
        };

        /// <summary>Gli altri, da cui si pesca a caso.</summary>
        public static readonly string[] Altri =
        {
            "Rosa", "Gino", "Anna", "Marco", "Lucia", "Paolo", "Giulia", "Luca", "Francesca", "Andrea",
            "Chiara", "Matteo", "Sara", "Davide", "Elena", "Simone", "Laura", "Stefano", "Silvia", "Roberto",
            "Valentina", "Alessandro", "Federica", "Giorgio", "Marta", "Fabio", "Paola", "Antonio", "Teresa", "Franco",
            "Giovanna", "Salvatore", "Carla", "Vincenzo", "Rita", "Pietro", "Elisa", "Riccardo", "Monica", "Enrico",
            "Alba", "Mario", "Ilaria", "Carlo", "Daniela", "Bruno", "Sofia", "Giuseppe", "Ada", "Nicola",
            "Irene", "Emma", "Michele", "Gabriella", "Sergio", "Nadia", "Alberto", "Rosaria", "Massimo", "Lina",
            "Renato", "Agnese", "Ugo", "Livia", "Dario", "Noemi", "Guido", "Ornella", "Ivo", "Tina",
            "Raffaele", "Cinzia", "Corrado", "Bianca", "Ettore", "Wanda", "Nino", "Gemma", "Aldo", "Iole",
            "Remo", "Clara", "Ottavio", "Delia", "Lorenzo", "Fiorella", "Arturo", "Mirella", "Filippo", "Graziella",
            "Angelo", "Vera", "Emilio", "Luisa", "Ernesto", "Pina", "Cesare", "Liliana", "Rocco", "Sandra",
            "Ruggero", "Assunta", "Tullio", "Nella", "Gaetano", "Edda", "Osvaldo", "Marisa", "Silvio", "Concetta",
            "Elio", "Lia", "Luigi", "Amalia", "Ivano", "Norma", "Walter", "Dora", "Armando", "Nives",
            "Fausto", "Olga", "Amir", "Fatima", "Chen", "Mei", "Ion", "Kofi", "Aisha", "Omar",
            "Yusuf", "Ana", "Dimitri", "Svetlana", "Raj", "Priya", "Ines", "Tobia", "Greta", "Sauro"
        };

        public static int Massimo => Richiesti.Length + Altri.Length;

        /// <summary>Un nome per ogni id da 0 a quanti - 1.</summary>
        public static string[] Assegna(int seme, int quanti)
        {
            if (quanti < 0 || quanti > Massimo)
                throw new ArgumentOutOfRangeException(nameof(quanti), $"Al massimo {Massimo} nomi.");

            var caso = new CasoEstetico(seme);
            var altri = new List<string>(Altri);
            caso.Mescola(altri);

            var scelti = new List<string>(quanti);
            var richiesti = new List<string>(Richiesti);
            caso.Mescola(richiesti);
            for (int i = 0; i < quanti; i++)
                scelti.Add(i < richiesti.Count ? richiesti[i] : altri[i - richiesti.Count]);

            caso.Mescola(scelti);
            return scelti.ToArray();
        }

        /// <summary>SplitMix64: piccolo, uguale su ogni piattaforma, separato dalla simulazione.</summary>
        private sealed class CasoEstetico
        {
            private ulong _stato;

            public CasoEstetico(int seme) => _stato = 0x6E6F6D69UL ^ (ulong)(uint)seme * 0x9E3779B97F4A7C15UL;

            private ulong Prossimo()
            {
                ulong z = _stato += 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }

            public void Mescola<T>(IList<T> lista)
            {
                for (int i = lista.Count - 1; i > 0; i--)
                {
                    int j = (int)(Prossimo() % (ulong)(i + 1));
                    (lista[i], lista[j]) = (lista[j], lista[i]);
                }
            }
        }
    }
}
