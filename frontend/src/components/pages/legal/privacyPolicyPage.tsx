import { LegalDocumentVersions } from "../../../legal/legalDocumentVersions";
import LegalDocumentPage from "./legalDocument";
import policy from "../../../legal/privacy-policy-v1.0.md?raw";
export default function PrivacyPolicyPage()
{
    return (
        <section>
            <LegalDocumentPage
                version={LegalDocumentVersions.privacyPolicy}
                content={policy}/>
        </section>
    )
}