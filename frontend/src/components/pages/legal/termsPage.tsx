import terms from "../../../legal/terms-v1.0.md?raw";
import { LegalDocumentVersions } from "../../../legal/legalDocumentVersions";
import LegalDocumentPage from "./legalDocument";

export default function TermsPage()
{
    return (
        <section>
            <LegalDocumentPage
                version={LegalDocumentVersions.terms}
                content={terms}/>
        </section>
    )
}