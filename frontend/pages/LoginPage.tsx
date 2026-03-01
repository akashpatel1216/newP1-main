import { useState } from "react";
import { flushSync } from "react-dom";
import { useNavigate, Link } from "react-router-dom";
import { useAuth } from "../context/AuthContext";
import { login } from "../services/authApi";

const LoginPage = () => {
  const { login: setAuth } = useAuth();
  const navigate = useNavigate();
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!username.trim() || !password) return;
    setLoading(true);
    setError(null);
    try {
      const res = await login({ username: username.trim(), password });
      if (res.success && res.token) {
        flushSync(() => setAuth(res.token, res.username));
        navigate("/select-level", { replace: true });
      } else {
        setError(res.message || "Login failed. Please try again.");
      }
    } catch {
      setError("Unable to reach the server. Is the backend running?");
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="min-h-screen bg-bg flex items-center justify-center p-6">
      <div className="w-full max-w-md">
        {/* Logo / Title */}
        <div className="text-center mb-8">
          <div className="inline-flex items-center justify-center w-16 h-16 rounded-2xl bg-primary/10 border border-primary/20 mb-4">
            <span className="text-primary text-2xl font-black">#</span>
          </div>
          <h1 className="text-3xl font-black text-white tracking-tight">
            Number Logic Game
          </h1>
          <p className="text-slate-400 text-sm mt-2">
            Sign in to continue your journey.
          </p>
        </div>

        {/* Card */}
        <div className="bg-card rounded-2xl border border-border p-6">
          <h2 className="text-lg font-bold text-white mb-5">Sign In</h2>

          {error && (
            <div className="mb-4 px-4 py-2.5 rounded-xl bg-red/10 border border-red/20 text-red text-sm">
              {error}
            </div>
          )}

          <form onSubmit={handleSubmit} className="flex flex-col gap-4">
            <div>
              <label className="block text-xs font-semibold text-slate-400 uppercase tracking-wide mb-2">
                Username
              </label>
              <input
                type="text"
                value={username}
                onChange={(e) => setUsername(e.target.value)}
                placeholder="Enter username"
                autoComplete="username"
                className="w-full px-4 py-3 rounded-xl bg-bg border border-border text-white
                           placeholder-slate-500 text-sm
                           focus:outline-none focus:border-primary/50 focus:ring-2 focus:ring-primary/20
                           transition-colors"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-400 uppercase tracking-wide mb-2">
                Password
              </label>
              <input
                type="password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                placeholder="Enter password"
                autoComplete="current-password"
                className="w-full px-4 py-3 rounded-xl bg-bg border border-border text-white
                           placeholder-slate-500 text-sm
                           focus:outline-none focus:border-primary/50 focus:ring-2 focus:ring-primary/20
                           transition-colors"
              />
            </div>

            <button
              type="submit"
              disabled={!username.trim() || !password || loading}
              className="w-full py-3 px-6 rounded-xl text-sm font-bold
                         bg-primary text-white hover:bg-primary-dark transition-colors
                         disabled:opacity-30 disabled:cursor-not-allowed mt-1"
            >
              {loading ? "Signing in…" : "Sign In"}
            </button>
          </form>

          <p className="text-center text-slate-500 text-xs mt-5">
            New player?{" "}
            <Link to="/register" className="text-primary hover:underline font-semibold">
              Create an account
            </Link>
          </p>
        </div>

        <p className="text-center text-slate-600 text-xs mt-6">CEN4020 – Project 1</p>
      </div>
    </div>
  );
};

export default LoginPage;
