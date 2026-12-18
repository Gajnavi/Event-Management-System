using System;
using System.Text;
using EventManagementSystem.Rules;

namespace EventManagementSystem.AdminSetup
{
    // Keyboard input for the setup tool
    // Passwords are read with no echo and are never printed or logged
    internal static class ConsoleInput
    {
        public static string ReadLine(string prompt)
        {
            Console.Write(prompt);
            string line = Console.ReadLine();
            if (line == null)
            {
                return string.Empty;
            }

            return line;
        }

        // Shows * for each character; Backspace removes the last one; Enter finishes
        public static string ReadPassword(string prompt)
        {
            Console.Write(prompt);
            StringBuilder builder = new StringBuilder();

            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(true);

                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    break;
                }

                if (key.Key == ConsoleKey.Backspace)
                {
                    if (builder.Length > 0)
                    {
                        builder.Length = builder.Length - 1;
                        Console.Write("\b \b");
                    }
                    continue;
                }

                // Control keys (arrows, Tab, Escape) are ignored
                if (char.IsControl(key.KeyChar))
                {
                    continue;
                }

                // Stop accepting characters past the policy maximum
                if (builder.Length < StaffRules.MaxPasswordLength + 1)
                {
                    builder.Append(key.KeyChar);
                    Console.Write("*");
                }
            }

            string password = builder.ToString();
            builder.Clear();
            return password;
        }
    }
}
