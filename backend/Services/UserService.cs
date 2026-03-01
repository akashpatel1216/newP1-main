using backendAPI.Models;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace backendAPI
{
    /// <summary>
    /// US14: Manages player registration, login, and JWT-style token generation/validation.
    /// Users are persisted to Data/users.json.  Tokens are signed HMAC-SHA256 JWTs
    /// generated without any external NuGet package.
    /// </summary>
    public class UserService
    {
        private readonly string _dataPath;
        private readonly string _jwtSecret;
        private List<User> _users = new();
        private readonly object _lock = new();

        public UserService(IConfiguration configuration)
        {
            _jwtSecret = configuration["Jwt:Secret"]
                ?? "number-logic-game-default-secret-32ch!";
            _dataPath = Path.Combine(Directory.GetCurrentDirectory(), "Data", "users.json");
            LoadUsers();
        }

        // ── Persistence ─────────────────────────────────────────────────────────

        private void LoadUsers()
        {
            var dir = Path.GetDirectoryName(_dataPath)!;
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            if (!File.Exists(_dataPath)) return;
            try
            {
                var json = File.ReadAllText(_dataPath);
                _users = JsonSerializer.Deserialize<List<User>>(json) ?? new();
            }
            catch { _users = new(); }
        }

        private void SaveUsers()
        {
            var dir = Path.GetDirectoryName(_dataPath)!;
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(_users,
                new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_dataPath, json);
        }

        // ── Public auth operations ───────────────────────────────────────────────

        public AuthResponse Register(RegisterRequest request)
        {
            lock (_lock)
            {
                if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                    return Fail("Username and password are required.");

                if (request.Username.Length < 3)
                    return Fail("Username must be at least 3 characters.");

                if (request.Password.Length < 4)
                    return Fail("Password must be at least 4 characters.");

                if (_users.Any(u => u.Username.Equals(request.Username, StringComparison.OrdinalIgnoreCase)))
                    return Fail("Username already taken. Please choose another.");

                var salt = GenerateSalt();
                var hash = HashPassword(request.Password, salt);
                var user = new User
                {
                    Id = Guid.NewGuid().ToString(),
                    Username = request.Username.Trim(),
                    PasswordHash = hash,
                    Salt = salt,
                    CreatedAt = DateTime.UtcNow.ToString("O")
                };

                _users.Add(user);
                SaveUsers();

                return new AuthResponse
                {
                    Success = true,
                    Token = GenerateToken(user),
                    Username = user.Username,
                    Message = "Registration successful. Welcome!"
                };
            }
        }

        public AuthResponse Login(LoginRequest request)
        {
            lock (_lock)
            {
                if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                    return Fail("Username and password are required.");

                var user = _users.FirstOrDefault(u =>
                    u.Username.Equals(request.Username, StringComparison.OrdinalIgnoreCase));

                if (user == null || HashPassword(request.Password, user.Salt) != user.PasswordHash)
                    return Fail("Invalid username or password.");

                return new AuthResponse
                {
                    Success = true,
                    Token = GenerateToken(user),
                    Username = user.Username,
                    Message = "Login successful."
                };
            }
        }

        // ── Token helpers (called by CustomJwtAuthHandler too) ───────────────────

        public string GenerateToken(User user)
        {
            var header = Base64UrlEncode(
                JsonSerializer.SerializeToUtf8Bytes(new { alg = "HS256", typ = "JWT" }));
            var payload = Base64UrlEncode(
                JsonSerializer.SerializeToUtf8Bytes(new
                {
                    sub = user.Id,
                    name = user.Username,
                    iat = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    exp = DateTimeOffset.UtcNow.AddDays(30).ToUnixTimeSeconds()
                }));
            var content = $"{header}.{payload}";
            var sig = Sign(content, _jwtSecret);
            return $"{content}.{sig}";
        }

        public bool ValidateToken(string token, out string? username)
        {
            username = null;
            try
            {
                var parts = token.Split('.');
                if (parts.Length != 3) return false;

                if (parts[2] != Sign($"{parts[0]}.{parts[1]}", _jwtSecret)) return false;

                var payloadBytes = Base64UrlDecode(parts[1]);
                using var doc = JsonDocument.Parse(payloadBytes);

                var exp = doc.RootElement.GetProperty("exp").GetInt64();
                if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > exp) return false;

                username = doc.RootElement.GetProperty("name").GetString();
                return !string.IsNullOrEmpty(username);
            }
            catch { return false; }
        }

        // ── Crypto helpers ───────────────────────────────────────────────────────

        private static string GenerateSalt()
        {
            var bytes = new byte[16];
            RandomNumberGenerator.Fill(bytes);
            return Convert.ToBase64String(bytes);
        }

        private static string HashPassword(string password, string salt)
        {
            var data = Encoding.UTF8.GetBytes(password + salt);
            var hash = SHA256.HashData(data);
            return Convert.ToBase64String(hash);
        }

        private static string Sign(string data, string secret)
        {
            var key = Encoding.UTF8.GetBytes(secret);
            var msg = Encoding.UTF8.GetBytes(data);
            using var hmac = new HMACSHA256(key);
            return Base64UrlEncode(hmac.ComputeHash(msg));
        }

        private static string Base64UrlEncode(byte[] input) =>
            Convert.ToBase64String(input).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private static byte[] Base64UrlDecode(string input)
        {
            var s = input.Replace('-', '+').Replace('_', '/');
            while (s.Length % 4 != 0) s += "=";
            return Convert.FromBase64String(s);
        }

        private static AuthResponse Fail(string message) =>
            new() { Success = false, Message = message };
    }
}
