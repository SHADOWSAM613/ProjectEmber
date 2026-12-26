using NUnit.Framework;
namespace Ember.Tests {
    public sealed class StageCueRulesTests {
        [Test] public void M2101_RangeAndOcclusion(){
            foreach(float r in new[]{1.65f,2.4f}){
                Assert.IsTrue(StageCues.Candidate(r,r,true));
                Assert.IsFalse(StageCues.Candidate(r+.001f,r,true));
                Assert.IsFalse(StageCues.Candidate(.01f,r,false));
            }
        }
        [Test] public void M2102_CueBounds(){
            Assert.AreEqual(.5f,StageCues.Remaining(.25f,.5f));
            Assert.AreEqual(.25f,StageCues.Remaining(1,4));
            Assert.AreEqual(0f,StageCues.Remaining(-1,4));
            Assert.AreEqual(1f,StageCues.Remaining(5,4));
            CollectionAssert.AreEqual(new[]{0,16,48,112,112},System.Array.ConvertAll(new[]{0,1,2,3,4},StageCues.TicketMask));
        }
    }
}
