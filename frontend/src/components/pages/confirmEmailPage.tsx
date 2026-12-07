import { useEffect, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { getApiUrl } from "../../config/apiConfig";


type ConfirmationStatus = "loading" | "success" | "error";

export default function ConfirmEmailPage()
{
    const [searchParams] = useSearchParams();
    const [confirmationStatus, setConfirmationStatus] = useState<ConfirmationStatus>("loading");
    const userId = searchParams.get("userId");
    const token = searchParams.get("token");
    const apiUrl = getApiUrl();
    const [errorMsg, setErrorMsg] = useState<string | null>(null);
    useEffect(() => {
        async function confirmEmail() {
            if (!userId || !token) {
                setErrorMsg("Brak wymaganych parametrów");
                setConfirmationStatus("error");
                return;
            }
            try {
                const res = await fetch(`${apiUrl}/api/auth/confirm-email`, {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/json",
                    },
                    body: JSON.stringify({ UserId: userId, Token: token }),
                });
                const message = await res.json();
                if (!res.ok) {
                    setConfirmationStatus("error");
                    setErrorMsg(message || "Błąd podczas potwierdzania adresu e-mail");
                    return;
                }
                setConfirmationStatus("success");
            } catch (error) {
                setConfirmationStatus("error");
                setErrorMsg(`Wystąpił błąd podczas potwierdzania adresu e-mail ${(error as Error).message}`);
            }
        }
        confirmEmail();
    }, [userId, token]);

    return(
        <div className="auth-page">
            <div className="stack">
                <h1 className="page-title">Potwierdzenie adresu e-mail</h1>
                {confirmationStatus === "loading" && <p>Trwa potwierdzanie adresu e-mail...</p>}
                {confirmationStatus === "error" && <p>{errorMsg}</p>}
                {confirmationStatus === "success" && (

                <p>Twój adres e-mail został pomyślnie potwierdzony. Możesz teraz zalogować się do swojego konta.</p>
                
                )}
                <Link to="/login" className="button">Przejdź do logowania</Link>
            </div>
        </div> 
    )
}