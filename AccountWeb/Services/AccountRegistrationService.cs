using AccountWeb.Models;
using MySql.Data.MySqlClient;
using ServerCore.Security;
using System;
using System.Text.RegularExpressions;

namespace AccountWeb.Services
{
    public sealed class AccountRegistrationService
    {
        private static readonly Regex UsernameRegex = new Regex("^[A-Za-z0-9_]{4,16}$", RegexOptions.Compiled);
        private static readonly Regex PasswordRegex = new Regex("^[A-Za-z0-9]{6,16}$", RegexOptions.Compiled);

        private readonly string _loginConfigPath;

        public AccountRegistrationService(Microsoft.Extensions.Configuration.IConfiguration configuration)
        {
            _loginConfigPath = configuration["Registration:LoginConfigPath"];
        }

        public (bool Success, string Message) Register(RegisterAccountRequest request)
        {
            if (request == null)
                return (false, "Dados de cadastro inválidos.");

            string username = (request.Username ?? string.Empty).Trim();
            string password = request.Password ?? string.Empty;
            string confirmPassword = request.ConfirmPassword ?? string.Empty;

            if (!UsernameRegex.IsMatch(username))
                return (false, "O login deve ter de 4 a 16 caracteres usando apenas letras, números ou underscore.");

            if (!PasswordRegex.IsMatch(password))
                return (false, "A senha deve ter de 6 a 16 caracteres usando apenas letras e números.");

            if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
                return (false, "A confirmação da senha não confere.");

            try
            {
                LoginConfigReader loginConfig = LoginConfigReader.Load(_loginConfigPath);
                string connectionString =
                    $"Server={loginConfig.Hostname};Port={loginConfig.Port};Database={loginConfig.Database};Uid={loginConfig.Username};Password={loginConfig.Password};charset=utf8;";

                using var connection = new MySqlConnection(connectionString);
                connection.Open();

                using (var existsCommand = connection.CreateCommand())
                {
                    existsCommand.CommandText = "SELECT COUNT(*) FROM account WHERE name = @name;";
                    existsCommand.Parameters.AddWithValue("@name", username);

                    long existingAccounts = Convert.ToInt64(existsCommand.ExecuteScalar());
                    if (existingAccounts > 0)
                        return (false, "Esse login já existe. Escolha outro nome.");
                }

                using (var insertCommand = connection.CreateCommand())
                {
                    insertCommand.CommandText = @"
INSERT INTO account
    (name, password, last_login, `lock`, vip, type, mac_addr, lock_expire)
VALUES
    (@name, @password, 0, 0, 0, 2, '000000000000', 0);";

                    insertCommand.Parameters.AddWithValue("@name", username);
                    insertCommand.Parameters.AddWithValue("@password", WhirlpoolHash.Hash(password));
                    insertCommand.ExecuteNonQuery();
                }

                return (true, "Conta criada com sucesso. Agora você já pode entrar no jogo.");
            }
            catch (Exception ex)
            {
                return (false, $"Não foi possível criar a conta: {ex.Message}");
            }
        }
    }
}
