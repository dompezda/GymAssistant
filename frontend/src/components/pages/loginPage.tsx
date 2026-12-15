import { useRef, useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import useAuth from "../../auth/useAuth";
import {
    type AuthError,
} from "../../auth/authContext";
import { getApiUrl } from "../../config/apiConfig";

export default function LoginPage() {

    const [email, setEmail] = useState("");
    const [password, setPassword] = useState("");
    const [error, setError] = useState("");
    const { login } = useAuth();
    const [isLogging,setIsLogging] = useState<boolean>(false);
    const isLoggingRef = useRef<boolean>(false);
    const navigate = useNavigate();
    const location = useLocation();
    const state = location.state as { info?: string } | null;
    const [canResendActivation , setCanResendActivation] = useState<boolean>(false);
    const apiUrl = getApiUrl();
    const [info, setInfo] = useState(state?.info ?? "");
    const isResendingActivationRef = useRef<boolean>(false);
    const [isResendingActivation, setIsResendingActivation] = useState<boolean>(false);

    async function getNewActivationLink(email: string): Promise<void> {
        if(!email) return;
        if (isResendingActivationRef.current || isLoggingRef.current) return;
        setInfo("");
        setIsResendingActivation(true);
        isResendingActivationRef.current = true;
        setError("");
        try
        {
            const res =await fetch (`${apiUrl}/api/auth/resend-confirmation-email`, {
                method: "POST",
                headers: {
                "Content-Type": "application/json",
                },
                body: JSON.stringify({ email: email }),
            });    
            if(!res.ok)
            {
                setError("Nie udało się wysłać linku aktywacyjnego. Spróbuj ponownie później.");
                return;
            }
            setInfo("Jeśli konto wymaga aktywacji, link został wysłany.");
        }
        catch
        {
            setError("Nie udało się wysłać linku aktywacyjnego. Spróbuj ponownie później.");
        }
        finally
        {
            setIsResendingActivation(false);
            isResendingActivationRef.current = false;
        }
        return;
    }

    async function handleLogin(): Promise<void> {
    if (isLoggingRef.current || isResendingActivationRef.current) return;
    setCanResendActivation(false);
    isLoggingRef.current = true;
    setIsLogging(true);
    setError("");
    setInfo("");
        try {
            const res = await login(email, password) ;
            if(!res.privacyPolicyAcknowledged || !res.termsAccepted)
            {
                navigate("/documents-acceptance", {
                    state: {
                        termsAccepted: res.termsAccepted,
                        privacyPolicyAcknowledged: res.privacyPolicyAcknowledged
                    },
                });
            }  
            else
                navigate("/main-menu");
        } catch (err) {
            if (err instanceof TypeError) {
                setError("Nie udało się połączyć z serwerem. Spróbuj ponownie.");
                return;
            }
            if(err instanceof Object && "code" in err && "message" in err) {
                const authError = err as AuthError;

                setError(authError.message);
                setCanResendActivation(authError.code === "EmailNotConfirmed");
            }
            else
            {
                setError((err as Error).message);
            }
        }
        finally
        {
            setIsLogging(false);
            isLoggingRef.current=false;
        }
    }

    return (

        <div className="auth-page">
            <h1 className="page-title">Logowanie</h1>
            <form
                className="modal-body"
                onSubmit={(e) => {
                    e.preventDefault();
                    void handleLogin();
                }}
            >
                <input
                    type="email"
                    autoComplete="email"
                    disabled={isLogging || isResendingActivation}
                    required
                    placeholder="Email"
                    value={email}
                    onChange={(e) => 
                    {
                        setError("");
                        setInfo("");
                        setEmail(e.target.value);
                        setCanResendActivation(false);
                    }
                }
                            
                />
                <input
                    type="password"
                    required
                    autoComplete="current-password"
                    placeholder="Hasło"
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                />
                {info && <p>{info}</p>}
                {error && <p>{error}</p>}
                <button className="btn btn-primary" disabled={isLogging || isResendingActivation} type="submit">
                    {isLogging ? "Logowanie..." : "Zaloguj się"}
                </button>
                {canResendActivation && (
                    <button
                        disabled={isResendingActivation}
                        className="btn btn-secondary"
                        type="button"
                        onClick={() => getNewActivationLink(email)}
                        >
                        {isResendingActivation ? "Wysyłanie..." : "Wyślij ponownie link aktywacyjny"}
                    </button>
                )}
                <div className="auth-switch">
                    Nie masz konta? <Link to="/register">Zarejestruj się</Link>
                </div>
                <div className="auth-switch">
                    <Link to="/forgot-password">Zapomniałeś hasła?</Link>
                </div>
            </form>
            <div className="auth-switch legal-links">
                <Link to="/terms" target="_blank" rel="noopener noreferrer">
                    Regulamin
                </Link>
                {" · "}
                <Link to="/privacy-policy" target="_blank" rel="noopener noreferrer">
                    Polityka prywatności
                </Link>
            </div>
        </div>
    )
}