import { createContext } from "react";

export type AuthStatus =
    | "loading"
    | "authenticated"
    | "unauthenticated"
    | "error";

export type AuthUser = {
    id: string;
    email: string;
};

export type AuthError = {
    code: string;
    message: string;
};

export type AuthContextValue = {
    status: AuthStatus;
    user: AuthUser | null;
    login: (email: string, password: string) => Promise<LoginResult>;
    logout: () => Promise<void>;
    errorMessage : string | null
};

export type LoginResult = {
    termsAccepted: boolean;
    privacyPolicyAcknowledged: boolean;
};

export const AuthContext = createContext<AuthContextValue | undefined>(
    
    undefined
);