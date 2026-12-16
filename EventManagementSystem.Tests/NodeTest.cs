using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    // Imported inside the namespace so our LinkedList/Node win over any
    // System.Collections.Generic.LinkedList brought in by implicit usings.

    // UNIT TESTS - Node<T> (4 tests)
    [TestClass]
    public class NodeTests
    {
        // N01: a new node holds the data it was created with
        [TestMethod]
        public void N01_Constructor_StoresData()
        {
            Node<int> node = new Node<int>(42);

            Assert.AreEqual(42, node.GetData());
        }

        // N02: a new node is not linked to anything yet
        [TestMethod]
        public void N02_Constructor_NextIsNull()
        {
            Node<string> node = new Node<string>("A");

            Assert.IsNull(node.GetNext());
        }

        // N03: SetData replaces the stored value
        [TestMethod]
        public void N03_SetData_ReplacesData()
        {
            Node<string> node = new Node<string>("Old");

            node.SetData("New");

            Assert.AreEqual("New", node.GetData());
        }

        // N04: SetNext links one node to another
        [TestMethod]
        public void N04_SetNext_LinksNodes()
        {
            Node<int> first = new Node<int>(1);
            Node<int> second = new Node<int>(2);

            first.SetNext(second);

            Assert.AreSame(second, first.GetNext());
            Assert.AreEqual(2, first.GetNext().GetData());
        }
    }
}