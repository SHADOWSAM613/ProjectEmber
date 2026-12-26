using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace Ember.Tests
{
    public sealed class ZhTests
    {
        [Test] public void Z01_Font(){
            ZhUI.Warm();
            var font=Resources.Load<Font>("EmberZh");
            Assert.IsTrue(font.dynamic);
            foreach(char c in Resources.Load<TextAsset>("EmberZhChars").text.Trim())Assert.IsTrue(font.HasCharacter(c),c.ToString());
        }
        [Test] public void Z02_Relics(){
            var set=new System.Collections.Generic.HashSet<string>();
            foreach(Relic k in System.Enum.GetValues(typeof(Relic))){
                var d=AssetDatabase.LoadAssetAtPath<RelicDefinition>("Assets/_Game/Settings/Run/"+k+".asset");
                Assert.AreEqual(k,d.id);Assert.IsTrue(set.Add(d.title));
                StringAssert.IsMatch("^[一-龥]+$",d.title);
                Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(d.description,"[a-zA-Z]"));
                Assert.Greater(d.description.Length,4);
            }
            Assert.AreEqual(12,set.Count);
        }
        [Test] public void Z03_Dynamic(){
            foreach(MoveType m in System.Enum.GetValues(typeof(MoveType)))StringAssert.IsMatch("^[一-龥]+$",ZhUI.Move(m));
            foreach(Species k in System.Enum.GetValues(typeof(Species)))StringAssert.IsMatch("^[一-龥]+$",ZhUI.Name(k));
            Assert.AreEqual("留影   4",ZhUI.Effect("Burn   4"));
            Assert.AreEqual("提线   15",ZhUI.Effect("Storm   15"));
            Assert.AreEqual("双生   25",ZhUI.Effect("Blast   25"));
        }
    }
}
