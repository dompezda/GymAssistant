import { getApiUrl } from "../config/apiConfig";

type TokenResponse = {
    accessToken: string;
    expiresAtUtc: string;
};

const isLegalDocumentsAcceptanceRequired = async (
    response: Response
): Promise<boolean> => {
    if(response.status !==403)
        return false;

    try
    {
        const body = await response.clone().json();
        const code = body?.code;
        return code === "LEGAL_DOCUMENTS_ACCEPTANCE_REQUIRED"
    }
    catch
    {
        return false;
    }
};


const fetchWithAuth = async(
    path: string,
    options: RequestInit = {}
) =>
{
    const requestUrl = `${apiUrl}${path}`;
    const token = localStorage.getItem("accessToken");
    const headers = new Headers(options.headers);
    if (token) {
        headers.set("Authorization", `Bearer ${token}`);
    }
    const response = await fetch(requestUrl, { ...options, headers });
    if(response.status !== 401)
        return response;
    const currentToken = localStorage.getItem("accessToken");
    if (currentToken && currentToken !== token) {
        headers.set("Authorization", `Bearer ${currentToken}`);
        return fetch(requestUrl, { ...options, headers });
    }
    if (!refreshPromise) {
        refreshPromise = refreshAccessToken()
            .finally(() => {
                refreshPromise = null;
            });
    }

    const newJwtToken = await refreshPromise;
    if(!newJwtToken) {
        return response;
    }
    headers.set("Authorization", `Bearer ${newJwtToken}`);
    return fetch(requestUrl, { ...options, headers });
}

const apiUrl = getApiUrl();
let refreshPromise: Promise<string | null> | null = null;
export const fetchApi = async (path: string, options: RequestInit = {}) => {
    const response = await fetchWithAuth(path,options);
    if(await isLegalDocumentsAcceptanceRequired(response))
    {   
        window.dispatchEvent(
            new Event("legalDocumentsAcceptanceRequired")
        );
    }
    return response;
};

export const refreshAccessToken = async(): Promise<string | null> => {
    const response = await fetch(`${apiUrl}/api/auth/refresh`, {
        method: "POST",
        credentials: "include",
    });   
    if(!response.ok) {
        localStorage.removeItem("accessToken");
        localStorage.removeItem("expiresAtUtc");
        return null;
    }
    const data: TokenResponse = await response.json();
    localStorage.setItem("accessToken", data.accessToken);
    localStorage.setItem("expiresAtUtc", data.expiresAtUtc);
    return data.accessToken;
}

