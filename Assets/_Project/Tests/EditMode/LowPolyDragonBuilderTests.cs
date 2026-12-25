using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using GooGlory.EditorTools;

namespace GooGlory.Tests
{
    public class LowPolyDragonBuilderTests
    {
        [Test]
        public void BuildDragon_CreatesRootGameObject()
        {
            // Act
            var dragon = LowPolyDragonBuilder.BuildDragonGameObject("TestDragon");

            // Assert
            Assert.NotNull(dragon);
            Assert.AreEqual("TestDragon", dragon.name);
        }

        [Test]
        public void BuildDragon_HasRequiredParts()
        {
            // Act
            var dragon = LowPolyDragonBuilder.BuildDragonGameObject();

            // Assert key parts exist
            Assert.NotNull(dragon.transform.Find("Torso"));
            Assert.NotNull(dragon.transform.Find("Head"));
            Assert.NotNull(dragon.transform.Find("LowerJaw"));
            Assert.NotNull(dragon.transform.Find("Tongue"));
            Assert.NotNull(dragon.transform.Find("Eye_L"));
            Assert.NotNull(dragon.transform.Find("Eye_R"));
        }

        [Test]
        public void BuildDragon_LowerJawIsChildOfHead()
        {
            // Act
            var dragon = LowPolyDragonBuilder.BuildDragonGameObject();

            // Assert
            var lowerJaw = dragon.transform.Find("LowerJaw");
            var head = dragon.transform.Find("Head");

            Assert.NotNull(lowerJaw);
            Assert.NotNull(head);
            Assert.That(lowerJaw.parent, Is.SameAs(head));
        }

        [Test]
        public void BuildDragon_TongueIsChildOfLowerJaw()
        {
            // Act
            var dragon = LowPolyDragonBuilder.BuildDragonGameObject();

            // Assert
            var tongue = dragon.transform.Find("LowerJaw/Tongue");

            Assert.NotNull(tongue, "Tongue should be a child of LowerJaw");
        }
    }
}