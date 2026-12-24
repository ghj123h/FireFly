using System.Collections;
using System.Reflection;
using FireFly.Graph;
using Xunit;

namespace FireFly.Tests.Graph;

public class GraphTests {
    private static int GetEdgeListCapacity<TDir, TWeight>(Graph<TDir, TWeight> g)
        where TDir : struct, IGraphDirection<TDir> {
        object core = typeof(Graph<TDir, TWeight>)
            .GetField("_core", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(g)!;
        object edges = core.GetType()
            .GetField("edges", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(core)!;
        return (int)edges.GetType().GetProperty("Capacity")!.GetValue(edges)!;
    }

    [Fact]
    public void EdgeMultiplierMatchesDirection() {
        Assert.Equal(1, Directed.EdgeMultiplier);
        Assert.Equal(2, Undirected.EdgeMultiplier);
    }

    [Fact]
    public void ConstructorScalesEdgeCapacityByDirection() {
        Graph<Directed, NoWeight> dg = new(4, 5);
        Graph<Undirected, NoWeight> ug = new(4, 5);

        Assert.Equal(5, GetEdgeListCapacity(dg));
        Assert.Equal(10, GetEdgeListCapacity(ug));

        for (int i = 0; i < 5; i++) {
            dg.AddEdge(i % 4, (i + 1) % 4);
            ug.AddEdge(i % 4, (i + 1) % 4);
        }

        Assert.Equal(5, dg.EdgeCount);
        Assert.Equal(10, ug.EdgeCount);
        Assert.Equal(5, GetEdgeListCapacity(dg));
        Assert.Equal(10, GetEdgeListCapacity(ug));
    }
}
