using Reko.Core.Expressions;

namespace SeaOfNodes.Nodes;

public class TestNode : Node
{
    public TestNode(int nodeId, ConditionCode conditionCode, Node exp)
        : base(nodeId, null, exp)
    {
        this.ConditionCode = conditionCode;
    }

    public ConditionCode ConditionCode { get; }

    public Node Expression => this.InNodes[1]!;

    protected override string Name => $"Test({ConditionCode})";

    public override T Accept<T>(INodeVisitor<T> visitor)
    {
        return visitor.VisitTest(this);
    }

    public override T Accept<T, C>(INodeVisitor<T, C> visitor, C context)
    {
        return visitor.VisitTest(this, context);
    }

    protected override TextWriter DoWrite(TextWriter writer, HashSet<Node> visited)
    {
        throw new NotImplementedException();
    }
}