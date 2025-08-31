using Reko.Core;
using Reko.Core.Expressions;
using Reko.Core.Types;
using SeaOfNodes.Analyses;
using SeaOfNodes.Loading;
using SeaOfNodes.Nodes;
using SeaOfNodes.UnitTests.Loading;
using System.Runtime.CompilerServices;

namespace SeaOfNodes.UnitTests.Analyses
{
    [TestFixture]
    public class NodeValuePropagatorTests
    {
        private readonly FakeArchitecture arch;
        private readonly RegisterStorage r0;
        private readonly RegisterStorage r1;
        private readonly RegisterStorage r2;
        private readonly RegisterStorage r3;
        private readonly RegisterStorage psw;

        public NodeValuePropagatorTests()
        {
            this.arch = new FakeArchitecture();
            r0 = arch.GetRegister((StorageDomain)0, new(0, 32))!;
            r1 = arch.GetRegister((StorageDomain)1, new(0, 32))!;
            r2 = arch.GetRegister((StorageDomain)2, new(0, 32))!;
            r3 = arch.GetRegister((StorageDomain)3, new(0, 32))!;

            psw = RegisterStorage.Sysreg("psw", 0x42, PrimitiveType.Word32);

        }

        private void RunTest(
            string sExpected,
            Action<ProcedureBuilder> client,
            [CallerMemberName] string? caller = null)
        {
            var m = new ProcedureBuilder(
                arch,
                caller!,
                Address.Ptr32(0x1000));
            client(m);
            var proc = m.ToProcedure();
            var factory = new NodeFactory(proc);
            var loader = new Loader(proc, factory);
            Node node = loader.Load();
            //var x = NodePrinter.PrettyPrintSsa(node, 99);
            node = node.Propagate(factory);
            var sActual = NodePrinter.PrettyPrintSsa(node, 99);
            if (sExpected != sActual)
            {
                var x = NodePrinter.PrettyPrint(node, 99);
                Console.WriteLine(x);
                Console.WriteLine("=========");

                Console.WriteLine(sActual);
                Assert.That(sActual, Is.EqualTo(sExpected));
            }
        }


        private Identifier Reg(ProcedureBuilder m, string regName)
        {
            return m.Reg(arch.GetRegister(regName)!);
        }

        [Test]
        public void Nvp_ConstantFold_IAdd()
        {
            string sExpected =
            #region Expected
@"
def proc():

Nvp_ConstantFold_IAdd_entry:
l00001000:
    return
Nvp_ConstantFold_IAdd_exit:
    use r1:0x29<32>
    use r0:0x2A<32>

";
            #endregion

            RunTest(sExpected, m =>
            {
                var r0 = Reg(m, "r0");
                var r1 = Reg(m, "r1");

                m.Assign(r0, 1);
                m.Assign(r1, 41);
                m.Assign(r0, m.IAdd(r0, r1));
                m.Return();
            });
        }

        [Test]
        public void Nvp_TestOfCond()
        {
            var sExpected =
            #region
                @"
{ id:1, lbl:Start, in:[], out:[2,3,8,9,18] }

{ id:18, lbl:#0<32>, in:[1], out:[20] }
{ id:8, lbl:def_r0, in:[1], out:[24,20] }

{ id:3, lbl:<Entry>, in:[1], out:[5] }

{ id:5, lbl:l00001000, in:[3], out:[15] }

{ id:15, lbl:branch, in:[5,24], out:[16,17] }

{ id:17, lbl:15.true, in:[15], out:[7] }

{ id:16, lbl:15.false, in:[15], out:[6] }

{ id:6, lbl:l00001008, in:[16], out:[7] }

{ id:7, lbl:skip, in:[17,6], out:[19,20,9] }

{ id:9, lbl:def_r1, in:[1], out:[24,9,9,23] }
{ id:24, lbl: == , in:[_,8,9], out:[15] }
{ id:20, lbl:phi_20, in:[7,18,8], out:[21] }

{ id:19, lbl:return, in:[7], out:[4] }

{ id:4, lbl:<Exit>, in:[19], out:[2,21,23] }

{ id:23, lbl:use_r1, in:[4,9], out:[2] }
{ id:21, lbl:use_r0, in:[4,20], out:[2] }

{ id:2, lbl:Stop, in:[1,4,21,23], out:[] }


=========

def proc():
    v8 = r0
    v9 = r1
    
Nvp_TestOfCond_entry:
l00001000:
    v24 = v8  ==  v9
    branch v24 skip
l00001008:
skip:
    v20 = PHI(v18,v8)

    return
Nvp_TestOfCond_exit:
    use r1:v9
    use r0:v20
";
            #endregion

            RunTest(sExpected, m =>
            {
                var r0 = m.Reg(this.r0);
                var r1 = m.Reg(this.r1);
                var r2 = m.Reg(this.r2);
                var r3 = m.Reg(this.r3);
                var SCZ = m.FlagGroup(this.psw, 0x7, "SCZ");
                var Z = m.FlagGroup(this.psw, 0x1, "Z");

                m.Assign(SCZ, m.Cond(m.ISub(r0, r1)));
                m.Branch(m.Test(ConditionCode.EQ, Z), "skip");

                m.Assign(r0, 0);

                m.Label("skip");
                m.Return();
            });
        }
    }
}
