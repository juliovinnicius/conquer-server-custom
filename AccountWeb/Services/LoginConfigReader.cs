using System;
using System.Collections.Generic;
using System.IO;

namespace AccountWeb.Services
{
    public sealed class LoginConfigReader
    {
        public string Hostname { get; private set; }
        public string Username { get; private set; }
        public string Password { get; private set; }
        public string Database { get; private set; }
        public uint Port { get; private set; }

        public static LoginConfigReader Load(string configPath)
        {
            if (string.IsNullOrWhiteSpace(configPath))
                throw new InvalidOperationException("The Login.cfg path is not configured.");

            string fullPath = Path.GetFullPath(configPath);
            if (!File.Exists(fullPath))
                throw new FileNotFoundException("Could not find Login.cfg.", fullPath);

            var sections = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            string currentSection = string.Empty;

            foreach (string rawLine in File.ReadAllLines(fullPath))
            {
                string line = rawLine.Trim();
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith(";"))
                    continue;

                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    currentSection = line.Substring(1, line.Length - 2).Trim();
                    if (!sections.ContainsKey(currentSection))
                        sections[currentSection] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    continue;
                }

                int separatorIndex = line.IndexOf('=');
                if (separatorIndex <= 0 || string.IsNullOrEmpty(currentSection))
                    continue;

                string key = line.Substring(0, separatorIndex).Trim();
                string value = line.Substring(separatorIndex + 1).Trim();
                sections[currentSection][key] = value;
            }

            if (!sections.TryGetValue("MySQL", out var mysql))
                throw new InvalidOperationException("The Login.cfg file does not contain a [MySQL] section.");

            return new LoginConfigReader
            {
                Hostname = GetRequiredValue(mysql, "Hostname"),
                Username = GetRequiredValue(mysql, "Username"),
                Password = GetRequiredValue(mysql, "Password"),
                Database = GetRequiredValue(mysql, "Database"),
                Port = uint.Parse(GetRequiredValue(mysql, "Port"))
            };
        }

        private static string GetRequiredValue(IDictionary<string, string> section, string key)
        {
            if (!section.TryGetValue(key, out string value) || string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException($"The Login.cfg file is missing MySQL/{key}.");

            return value;
        }
    }
}
