using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace Ember.Tests
{
    public sealed class RegentRulesTests
    {
        [Test] public void E01_RegentAssets(){
            var p=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemies/Regent.prefab");
            var b=p.GetComponent<EnemyBrain>();b.data.Validate();
            Assert.AreEqual(900,b.data.hp);
            Assert.AreEqual(Species.Regent,b.data.kind);
            Assert.AreEqual(MoveType.Charge,b.data.primary.type);
            Assert.AreEqual(MoveType.Slash,b.data.secondary.type);
            Assert.AreEqual(b.data.radius,b.body.radius,.001f);
            Assert.IsNotNull(b.model.Find("Crown7"));
            var room=AssetDatabase.LoadAssetAtPath<RoomDefinition>("Assets/_Game/Settings/Run/Furnace.asset");
            Assert.AreEqual(1,room.waves.Length);
            Assert.AreEqual(1,room.waves[0].slots.Length);
            Assert.AreEqual(Species.Regent,room.waves[0].slots[0].kind);
        }
    }
}
