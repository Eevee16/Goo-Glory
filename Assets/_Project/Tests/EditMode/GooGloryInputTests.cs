using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GooGlory.Tests
{
    /// <summary>Controller-style detection and the on-screen button names.</summary>
    public class ControllerGlyphTests
    {
        [TestCase("DualSense Wireless Controller")]
        [TestCase("Wireless Controller")]            // how a DualShock 4 reports itself on Windows
        [TestCase("DualShock 4 Controller")]
        [TestCase("PS5 Controller")]
        [TestCase("PLAYSTATION(R)3 Controller")]
        public void PlayStationPadsAreRecognized(string name) =>
            Assert.AreEqual(PadStyle.PlayStation, ControllerGlyphs.StyleFromName(name));

        [TestCase("Xbox Wireless Controller")]       // contains "wireless controller" but is NOT a PlayStation pad
        [TestCase("Controller (Xbox One For Windows)")]
        [TestCase("XInput Controller")]
        [TestCase("8BitDo SN30 Pro")]                // unknown pads act like Xbox pads
        [TestCase("")]
        public void XboxAndUnknownPadsUseXboxNames(string name) =>
            Assert.AreEqual(PadStyle.Xbox, ControllerGlyphs.StyleFromName(name));

        [TestCase("Pro Controller")]
        [TestCase("Nintendo Switch Pro Controller")]
        public void SwitchPadsAreRecognized(string name) =>
            Assert.AreEqual(PadStyle.Switch, ControllerGlyphs.StyleFromName(name));

        [Test]
        public void NullNameIsSafe() => Assert.AreEqual(PadStyle.Xbox, ControllerGlyphs.StyleFromName(null));

        [Test]
        public void JoinAndLeaveLabelsMatchThePhysicalButtons()
        {
            Assert.AreEqual("A / Start", ControllerGlyphs.JoinLabel(PadStyle.Xbox));
            Assert.AreEqual("Cross / Options", ControllerGlyphs.JoinLabel(PadStyle.PlayStation));
            StringAssert.Contains("View", ControllerGlyphs.LeaveLabel(PadStyle.Xbox));
            StringAssert.Contains("Create", ControllerGlyphs.LeaveLabel(PadStyle.PlayStation));
        }

        [Test]
        public void JoinHint_ShowsEveryStyleWhenNoPadIsConnected()
        {
            string hint = ControllerGlyphs.JoinHint(new List<PadStyle>());
            StringAssert.Contains("Xbox", hint);
            StringAssert.Contains("PlayStation", hint);
        }

        [Test]
        public void JoinHint_ShowsOnlyTheConnectedStyle()
        {
            Assert.AreEqual("Cross / Options", ControllerGlyphs.JoinHint(new[] { PadStyle.PlayStation }));
            Assert.AreEqual("A / Start", ControllerGlyphs.JoinHint(new[] { PadStyle.Xbox, PadStyle.Xbox }));   // duplicates collapse
        }

        [Test]
        public void JoinHint_ListsBothWhenStylesAreMixed()
        {
            string hint = ControllerGlyphs.JoinHint(new[] { PadStyle.Xbox, PadStyle.PlayStation });
            StringAssert.Contains("A / Start", hint);
            StringAssert.Contains("Cross / Options", hint);
            StringAssert.Contains(" or ", hint);
        }
    }

    /// <summary>
    /// Guards the input asset: every action must work on keyboard + mouse AND on any gamepad, and the gamepad
    /// bindings must use the generic layout so Xbox, PlayStation, and Switch pads all control identically.
    /// </summary>
    public class InputBindingTests
    {
        const string AssetPath = "Assets/_Project/Input/GooGloryControls.inputactions";
        static readonly string[] ButtonActions = { "Dodge", "Attack", "Interact", "LaunchA", "LaunchB", "CycleSlot1", "CycleSlot2" };

        InputActionAsset asset;

        [SetUp] public void SetUp() => asset = InputActionAsset.FromJson(File.ReadAllText(AssetPath));
        [TearDown] public void TearDown() => Object.DestroyImmediate(asset);

        IEnumerable<InputBinding> Bindings(string action, string group) =>
            asset.FindAction(action, true).bindings.Where(b =>
                !b.isComposite && (b.groups ?? "").Split(';').Contains(group));

        [Test]
        public void EveryActionTheGameReadsExists()
        {
            foreach (var name in new[] { "Move", "Aim", "Pointer" }.Concat(ButtonActions))
                Assert.IsNotNull(asset.FindAction(name), $"missing action '{name}'");
        }

        [Test]
        public void EveryButtonActionWorksOnKeyboardMouseAndOnGamepad()
        {
            foreach (var name in ButtonActions.Concat(new[] { "Move" }))
            {
                Assert.IsNotEmpty(Bindings(name, "KeyboardMouse").ToList(), $"{name} has no keyboard/mouse binding");
                Assert.IsNotEmpty(Bindings(name, "Gamepad").ToList(), $"{name} has no gamepad binding");
            }
        }

        [Test]
        public void AimIsTheRightStickAndThePointerIsTheMouse()
        {
            Assert.IsNotEmpty(Bindings("Aim", "Gamepad").ToList());
            Assert.IsEmpty(Bindings("Aim", "KeyboardMouse").ToList());
            Assert.IsNotEmpty(Bindings("Pointer", "KeyboardMouse").ToList());
            Assert.IsEmpty(Bindings("Pointer", "Gamepad").ToList());
            Assert.AreEqual("<Mouse>/position", Bindings("Pointer", "KeyboardMouse").First().path);
        }

        [Test]
        public void MouseButtonsAreBound()
        {
            CollectionAssert.Contains(Bindings("Attack", "KeyboardMouse").Select(b => b.path).ToList(), "<Mouse>/leftButton");
            CollectionAssert.Contains(Bindings("LaunchA", "KeyboardMouse").Select(b => b.path).ToList(), "<Mouse>/rightButton");
            CollectionAssert.Contains(Bindings("LaunchB", "KeyboardMouse").Select(b => b.path).ToList(), "<Mouse>/middleButton");
        }

        [Test]
        public void GamepadBindingsUseTheGenericLayoutSoAnyPadWorks()
        {
            foreach (var action in asset.actions)
                foreach (var b in action.bindings.Where(b => (b.groups ?? "").Split(';').Contains("Gamepad")))
                    StringAssert.StartsWith("<Gamepad>/", b.path,
                        $"{action.name}: '{b.path}' is tied to one controller type");
        }

        [Test]
        public void KeyboardMouseSchemeRequiresTheKeyboardAndOnlyOptionallyTheMouse()
        {
            var scheme = asset.controlSchemes.First(s => s.name == "KeyboardMouse");
            Assert.AreEqual("KeyboardMouse", scheme.bindingGroup);

            var keyboard = scheme.deviceRequirements.First(r => r.controlPath == "<Keyboard>");
            var mouse = scheme.deviceRequirements.First(r => r.controlPath == "<Mouse>");
            Assert.IsFalse(keyboard.isOptional);
            Assert.IsTrue(mouse.isOptional);
        }

        [Test]
        public void GamepadSchemeAcceptsAnyGamepad()
        {
            var scheme = asset.controlSchemes.First(s => s.name == "Gamepad");
            Assert.AreEqual("Gamepad", scheme.bindingGroup);
            Assert.IsTrue(scheme.deviceRequirements.Any(r => r.controlPath == "<Gamepad>" && !r.isOptional));
        }
    }
}
