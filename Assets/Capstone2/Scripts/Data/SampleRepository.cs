using System.Collections.Generic;
using UnityEngine;

namespace Capstone2
{
    // Esta interfaz permite incorporar un repositorio externo sin cambiar los visores.
    public interface ISampleRepository
    {
        IReadOnlyList<SampleData> Samples { get; }
        SampleData Find(string id);
    }

    [CreateAssetMenu(menuName = "Capstone 2/Catálogo local", fileName = "SampleRepository")]
    public sealed class SampleRepository : ScriptableObject, ISampleRepository
    {
        [SerializeField] private List<SampleData> samples = new List<SampleData>();
        public IReadOnlyList<SampleData> Samples => samples;
        public void SetSamples(IEnumerable<SampleData> entries)
        {
            samples.Clear();
            foreach (var entry in entries)
                if (entry != null && !samples.Contains(entry)) samples.Add(entry);
        }
        public SampleData Find(string id) => samples.Find(sample => sample != null && sample.id == id);
    }
}
