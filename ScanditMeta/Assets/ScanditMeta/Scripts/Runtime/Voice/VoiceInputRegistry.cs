using System;
using System.Collections.Generic;

namespace ScanditMeta.Voice
{
    /// <summary>
    /// Lets optional voice engines plug in without this assembly referencing them.
    /// Picovoice's Unity package has no assembly definition, so its adapter lives in
    /// Assembly-CSharp (Assets/ScanditMeta/Integrations/Picovoice) and registers itself here
    /// before the first scene loads.
    /// </summary>
    public static class VoiceInputRegistry
    {
        private static readonly List<Func<IVoiceInput>> Factories = new List<Func<IVoiceInput>>();

        public static void Register(Func<IVoiceInput> factory)
        {
            if (factory != null)
            {
                Factories.Add(factory);
            }
        }

        public static List<IVoiceInput> CreateAll()
        {
            var inputs = new List<IVoiceInput>();
            foreach (var factory in Factories)
            {
                inputs.Add(factory());
            }

            return inputs;
        }

        public static int Count => Factories.Count;
    }
}
