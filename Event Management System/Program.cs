using EventManagementSystem.Repositories;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace EventManagementSystem
{
    internal class Program
    {
        //HELPER METHODS FOR TESTING
        private static int passedTests = 0;
        private static int failedTests = 0;


        private static void Check<T>(string testName, T expected, T actual)
        {
            if (EqualityComparer<T>.Default.Equals(expected, actual))
            {
                Console.WriteLine("[PASS] " + testName);
                passedTests++;
            }
            else
            {
                Console.WriteLine("[FAIL] " + testName);
                Console.WriteLine("       Expected: " + expected);
                Console.WriteLine("       Actual: " + actual);

                failedTests++;
            }
        }

        private static void PrintTestSummary()
        {
            Console.WriteLine("\n===== TEST SUMMARY =====");

            Console.WriteLine("Total tests: " +
                (passedTests + failedTests));

            Console.WriteLine("Passed: " + passedTests);
            Console.WriteLine("Failed: " + failedTests);

            if (failedTests == 0)
            {
                Console.WriteLine("ALL TESTS PASSED!");
            }
            else
            {
                Console.WriteLine("SOME TESTS FAILED!");
            }
        }


        private static bool CompareNumbers(int data, int key)
        {
            return data == key;
        }


        private static void CheckException<TException>(
    string testName,
    Action operation,
    string expectedParamName)
    where TException : ArgumentException
        {
            try
            {
                operation();

                Check(testName, true, false);
            }
            catch (ArgumentException ex)
            {
                Check(testName,
                    true,
                    ex.GetType() == typeof(TException) &&
                    ex.ParamName == expectedParamName);
            }
        }




        static void Main(string[] args)
        {

                      




        }

    }
}
