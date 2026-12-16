using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    // Shared helpers used by the test classes.
    internal static class TestHelpers
    {
        // Runs an action and returns everything it printed to the console.
        // Needed because LinkedList.Display() and Search() write to Console.
        public static string CaptureConsole(Action action)
        {
            TextWriter original = Console.Out;
            StringWriter writer = new StringWriter();
            Console.SetOut(writer);
            try
            {
                action();
            }
            finally
            {
                Console.SetOut(original);
            }
            return writer.ToString();
        }

        // Splits captured console output into non-empty lines.
        public static string[] Lines(string output)
        {
            return output.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        }

        // Asserts that an action throws exactly TException.
        public static void AssertThrows<TException>(Action action) where TException : Exception
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                if (ex.GetType() == typeof(TException))
                {
                    return;
                }
                Assert.Fail("Expected " + typeof(TException).Name + " but got " + ex.GetType().Name);
            }
            Assert.Fail("Expected " + typeof(TException).Name + " but no exception was thrown");
        }
    }
}

