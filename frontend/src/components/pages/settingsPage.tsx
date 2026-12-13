import { Link, useNavigate } from "react-router-dom";

export default function SettingsPage() {

  const navigate = useNavigate();
  return (
    <section className="page stack templates-page">
      <div className="page-header">
          <button className="btn back-button" onClick={() => navigate("/")}>
            ← Wróć
          </button>
          <header>
            <h1 className="page-title">Ustawienia</h1>
          </header>
       </div>
      <div>
      <h2>Informacje prawne</h2>
      <Link to="/terms" target="_blank" rel="noopener noreferrer">
          Regulamin GymAssistant
      </Link>
      </div>
      <div>
      <Link to="/privacy-policy" target="_blank" rel="noopener noreferrer">
          Polityką Prywatności.
      </Link>
      </div>
    </section>
  );
}