import { useRef, useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";

import { LegalDocumentVersions } from "../../legal/legalDocumentVersions";
import { fetchApi } from "../../api/fetchApi";

export default function DocumentsAcceptancePage() {
    const navigate = useNavigate();
    const location = useLocation();
    const state = location.state as { termsAccepted: boolean, privacyPolicyAcknowledged:boolean, returnTo?:string } | null;
    const [termsAccepted, setTermsAccepted] = useState(state?.termsAccepted ?? false);
    const [privacyPolicyAcknowledged, setPrivacyPolicyAcknowledged] = useState(state?.privacyPolicyAcknowledged ?? false);
    const isConfirmingRef = useRef<boolean>(false);
    const [isConfirming, setIsConfirming] = useState<boolean>(false);
    const [error,setError] = useState<string>();
    async function handleSubmit(): Promise<void> {
        if(isConfirmingRef.current) return;
        if(!termsAccepted || !privacyPolicyAcknowledged)
            return;
        isConfirmingRef.current=true;
        setIsConfirming(true);
        try
        {
            const res = await fetchApi("/api/auth/accept-documents", {
                method: "POST",
                headers: {
                "Content-Type": "application/json",
                },
                body: JSON.stringify({
                TermsAccepted:termsAccepted,
                PrivacyPolicyAcknowledged:privacyPolicyAcknowledged,
                TermsVersion: LegalDocumentVersions.terms,
                PrivacyPolicyVersion: LegalDocumentVersions.privacyPolicy
                }),
            })
            
            if(res.ok)
            {
                navigate(state?.returnTo ?? "/main-menu", {
                    replace: true
                });
            }
            else
            {
                throw new Error("Błąd serwera. Nie udało się zaakceptować dokumentów");
            }         

        }
        catch
        {
            setError("Błąd przy akceptacji");
        }
        finally
        {
            isConfirmingRef.current=false;
            setIsConfirming(false);
        }
    }

    return(
        <section className="page stack templates-page">
        <div className="page-header">
            <header>
                <h1 className="page-title">Akceptacja regulaminów</h1>
            </header>
        </div>
        {error && <p>{error}</p>}
        <form
        className="modal-body"
         onSubmit={(e) => {
                    e.preventDefault();
                    void handleSubmit();
                }}>
            <div>
            <label>
                <input
                    type="checkbox"
                    required
                    checked={termsAccepted}
                    onChange={(e) => setTermsAccepted(e.target.checked)}
                />
                Akceptuję{" "}
                <Link to="/terms" target="_blank" rel="noopener noreferrer">
                    regulamin GymAssistant.
                </Link>
            </label>
            </div>
            <div>
            <label>
                <input
                    type="checkbox"
                    required
                    checked={privacyPolicyAcknowledged}
                    onChange={(e) => setPrivacyPolicyAcknowledged(e.target.checked)}
                />
                Zapoznałem się z{" "}
                <Link to="/privacy-policy" target="_blank" rel="noopener noreferrer">
                    polityką prywatności.
                </Link>
            </label>
            </div>
            <button disabled={isConfirming} className="btn btn-primary" type="submit">
                {isConfirming ? "Zapisywanie..." : "Zaakceptuj"}
            </button>
        </form>
            
        </section>
    );
}