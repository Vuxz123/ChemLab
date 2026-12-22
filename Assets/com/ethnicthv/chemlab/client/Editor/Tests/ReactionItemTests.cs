using System;
using System.Reflection;
using com.ethnicthv.chemlab.client.ui.menu.newreaction;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class ReactionItemTests
    {
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        private GameObject _root;

        [TearDown]
        public void DestroyItem()
        {
            UnityEngine.Object.DestroyImmediate(_root);
        }

        private Component CreateItem(Type type)
        {
            _root = new GameObject(type.Name);
            var item = _root.AddComponent(type);
            foreach (var field in type.GetFields(Private))
            {
                if (field.FieldType != typeof(TMP_InputField)) continue;
                var input = new GameObject(field.Name).AddComponent<TMP_InputField>();
                input.transform.SetParent(_root.transform);
                input.text = field.Name == "reactantIdInput" ? Molecules.Water.GetFullID() : "2";
                field.SetValue(item, input);
            }

            type.GetMethod("Awake", Private).Invoke(item, null);
            return item;
        }

        private static TMP_InputField Input(Component item, string name)
        {
            return (TMP_InputField)item.GetType().GetField(name, Private).GetValue(item);
        }

        private static void Submit(TMP_InputField input, string text)
        {
            input.text = text;
            input.onSubmit.Invoke(text);
        }

        private static bool IsValid(Component item)
        {
            return (bool)item.GetType().GetMethod("IsValid").Invoke(item, null);
        }

        [TestCase(typeof(ReactantItemController))]
        [TestCase(typeof(ProductItemController))]
        [TestCase(typeof(CatalystItemController))]
        public void SubmitId_KeepsAKnownIdAndClearsAnUnknownOne(Type type)
        {
            var input = Input(CreateItem(type), "reactantIdInput");

            Submit(input, "water");
            Assert.AreEqual("water", input.text);

            Submit(input, "no_such_molecule");
            Assert.AreEqual("", input.text);
        }

        [TestCase(typeof(ReactantItemController), "ratioInput")]
        [TestCase(typeof(ReactantItemController), "orderInput")]
        [TestCase(typeof(ProductItemController), "ratioInput")]
        [TestCase(typeof(CatalystItemController), "orderInput")]
        public void SubmitNumber_NotANumber_ResetsThatFieldOnly(Type type, string field)
        {
            var item = CreateItem(type);

            Submit(Input(item, field), "abc");

            Assert.AreEqual("1", Input(item, field).text);
            foreach (var other in new[] { "ratioInput", "orderInput" })
            {
                if (other == field || type.GetField(other, Private) == null) continue;
                Assert.AreEqual("2", Input(item, other).text, other);
            }
        }

        [TestCase(typeof(ReactantItemController), "ratioInput")]
        [TestCase(typeof(ReactantItemController), "orderInput")]
        [TestCase(typeof(ProductItemController), "ratioInput")]
        [TestCase(typeof(CatalystItemController), "orderInput")]
        public void IsValid_NumberTypedWithoutSubmitting_RefusesText(Type type, string field)
        {
            var item = CreateItem(type);
            Assert.IsTrue(IsValid(item));

            Input(item, field).text = "abc";

            Assert.IsFalse(IsValid(item));
        }
    }
}
