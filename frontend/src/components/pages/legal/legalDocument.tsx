import Markdown from "react-markdown";
import "./legalPage.css"
type LegalDocumentPageProps = {
    content: string;
    version: string;
};

export default function LegalDocumentPage(props:LegalDocumentPageProps)
{
    return(
        <section className="legal-page">
            <p>Wersja dokumentu: {props.version}</p>
            <Markdown>{props.content}</Markdown>
        </section>
    )
}