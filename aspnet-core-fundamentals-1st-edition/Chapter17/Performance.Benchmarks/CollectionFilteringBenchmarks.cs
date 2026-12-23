using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using System.Collections.Generic;
using System.Linq;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(RuntimeMoniker.Net10_0)]
public class CollectionFilteringBenchmarks
{
    private List<int> _data = null!;

    [GlobalSetup]
    public void Setup()
    {
        _data = Enumerable.Range(1, 10000).ToList();
    }

    [Benchmark(Baseline = true)]
    public List<int> LinqWhereToList()
    {
        return _data.Where(x => x % 2 == 0).ToList();
    }

    [Benchmark]
    public List<int> ImperativeLoop()
    {
        var result = new List<int>(_data.Count / 2);
        foreach (var item in _data)
        {
            if (item % 2 == 0)
            {
                result.Add(item);
            }
        }
        return result;
    }

    [Benchmark]
    public List<int> LinqWithCapacity()
    {
        var result = new List<int>(_data.Count / 2);
        result.AddRange(_data.Where(x => x % 2 == 0));
        return result;
    }
}
