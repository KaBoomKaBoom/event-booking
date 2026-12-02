import { useNavigate, Link } from "react-router-dom";
import { useSession } from "../state/session";
import { apiClient } from "../api/client";

export function NavSession() {
  const { role, setSession } = useSession();
  const navigate = useNavigate();

  if (role === "loading") {
    return <span>Checking session…</span>;
  }

  if (role === null) {
    return (
      <>
        <Link to="/login">Log in</Link> | <Link to="/register">Register</Link>
      </>
    );
  }

  async function handleLogout() {
    try {
      await apiClient.post("/auth/logout", undefined);
    } finally {
      setSession(null);
      navigate("/");
    }
  }

  return (
    <>
      <span>Signed in ({role})</span> |{" "}
      <button type="button" onClick={handleLogout}>
        Log out
      </button>
    </>
  );
}
