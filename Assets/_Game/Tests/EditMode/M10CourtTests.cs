using NUnit.Framework;
using UnityEngine;
namespace Ember.Tests
{
    public sealed class M10CourtTests
    {
        [Test] public void M1001_AssetsAndPreview(){
            var room=ScriptableObject.CreateInstance<RoomDefinition>();
            try{
                room.Defaults();
                Assert.AreEqual(11,CourtView.Count(room));
                var chars=Resources.Load<TextAsset>("EmberZhChars").text;
                var names=new System.Collections.Generic.HashSet<string>();
                for(int i=1;i<=6;i++){
                    var tex=Resources.Load<Texture2D>("Court/Court"+i);
                    Assert.NotNull(tex);Assert.AreEqual(2048,tex.width);Assert.Greater(tex.mipmapCount,1);
                    Assert.IsTrue(names.Add(CourtView.Title(i)));
                    foreach(char c in CourtView.Preview(room,i))Assert.IsTrue(chars.Contains(c.ToString()),c.ToString());
                }
            }finally{Object.DestroyImmediate(room);}
        }
        [Test] public void M1002_ActualNotNominal(){
            var p=new HitTotals();
            p.Add(41,"Burn",4);p.Add(41,"Burn",2);p.Add(41,"Burn",4);
            p.Add(41,"Blast",7);p.Add(41,"Blast",25);p.Add(41,"Blast",2);
            Assert.AreEqual(6,p.Hits);
            Assert.AreEqual("留影 10   ·   双生 34",ZhUI.Effect(p.Label()));
            p.Add(42,"Storm",12);p.Add(42,"Storm",15);
            Assert.AreEqual("提线 27",ZhUI.Effect(p.Label()));
            p.Reset();Assert.AreEqual("",p.Label());Assert.AreEqual(0,p.Hits);
        }
    }
}
