import {
  createBrowserRouter,
  createRoutesFromElements,
  RouterProvider,
  Route,
  Navigate,
  Outlet,
  useNavigate,
  useLocation
} from "react-router-dom";
import MainMenu from "./components/mainMenu/mainMenu";
import ExercisesPage from "./components/pages/exercise/exercisesPage";
import SettingsPage from "./components/pages/settingsPage";
//import CreateExercisePage from "./components/pages/exercise/createExercisePage";

import WorkoutsTemplatesPage from "./components/pages/templates/workoutTemplatesPage";
import WorkoutTemplateBasicsPage from "./components/pages/templates/workoutTemplateBasicsPage";
import WorkoutTemplateExercisesPage from "./components/pages/templates/workoutTemplateExercisesPage";
import WorkoutTemplatePage from "./components/pages/templates/workoutTemplatePage";

import StartWorkoutPage from "./components/pages/session/startWorkoutPage";
import SelectWorkoutTemplatePage from "./components/pages/session/selectWorkoutTemplatePage";
import WorkoutSessionPage from "./components/pages/session/workoutSessionPage";
import WorkoutSessionSetupPage from "./components/pages/session/workoutSessionSetupPage";
import WorkoutSessionSummaryPage from "./components/pages/session/workoutSessionSummaryPage";
import WorkoutTemplateEdit from "./components/pages/templates/workoutTemplateEdit";
import WorkoutSessionsPage from "./components/pages/session/workoutSessionsPage";
import ExerciseHistory from "./components/pages/exercise/exerciseHistory";
import LoginPage from "./components/pages/loginPage";
import AuthProvider from "./auth/AuthProvider";
import { ProtectedRoute } from "./auth/protectedRoute";
import RegisterPage from "./components/pages/registerPage";
import ForgotPasswordPage from "./components/pages/forgotPasswordPage";
import NewPasswordPage from "./components/pages/newPasswordPage";
import ConfirmEmailPage from "./components/pages/confirmEmailPage";
import PrivacyPolicyPage from "./components/pages/legal/privacyPolicyPage";
import TermsPage from "./components/pages/legal/termsPage";
import DocumentsAcceptancePage from "./components/pages/documentsAcceptancePage";
import { useEffect } from "react";

const router = createBrowserRouter(
  createRoutesFromElements(
    <Route element={<AppLayout />}>

      {/* Publiczne */}
      <Route path="/" element={<Navigate to="/main-menu" replace />} />
      <Route path="/login" element={<LoginPage />} />
      <Route path="/register" element={<RegisterPage />} />
      <Route path="/forgot-password" element={<ForgotPasswordPage />} />
      <Route path="/reset-password" element={<NewPasswordPage/>} />
      <Route path="/confirm-email" element={<ConfirmEmailPage />} />
      <Route path="/terms" element={<TermsPage />} />
      <Route path="/privacy-policy" element={<PrivacyPolicyPage />} />
      {/* Chronione */}
      <Route element={<ProtectedRoute />}>
        <Route path="/main-menu" element={<MainMenu />} />
        <Route path="/settings" element={<SettingsPage />} />
        <Route path="/documents-acceptance" element={<DocumentsAcceptancePage />}/>
        <Route path="/exercises" element={<ExercisesPage />} />
        <Route path="/exercises/:id/history" element={<ExerciseHistory/>}/>
        {/* <Route path="/exercises/create" element={<CreateExercisePage />} /> */}

        <Route path="/workout-templates" element={<WorkoutsTemplatesPage />} />
        <Route path="/workout-templates/create" element={<WorkoutTemplateBasicsPage />} />
        <Route path="/workout-templates/exercises" element={<WorkoutTemplateExercisesPage />} />
        <Route path="/workout-templates/:id" element={<WorkoutTemplatePage />} />
        <Route path="/workout-templates/:id/edit" element={<WorkoutTemplateEdit />} />

        <Route path="/workout-sessions/start" element={<StartWorkoutPage />} />
        <Route path="/workout-sessions/select-template" element={<SelectWorkoutTemplatePage />} />
        <Route path="/workout-sessions/setup" element={<WorkoutSessionSetupPage />} />
        <Route path="/workout-sessions/setup/from-template/:templateId" element={<WorkoutSessionSetupPage />} />
        <Route path="/workout-sessions/:id" element={<WorkoutSessionPage />} />
        <Route path="/workout-sessions/:id/summary" element={<WorkoutSessionSummaryPage/>} />
        <Route path="/workout-sessions" element={<WorkoutSessionsPage/>}/>
      </Route>
      <Route path="*" element={<div>Nie znaleziono strony</div>} />
    </Route>
  )
);

function AppLayout() {
  const navigate = useNavigate();
  const location = useLocation();

  
  useEffect(()=>
  {
    const handler = () =>
    {
      navigate("/documents-acceptance", {
      replace:true,
      state: {
          termsAccepted: false,
          privacyPolicyAcknowledged: false,
          returnTo: location.pathname + location.search + location.hash
        },
      });
    }
    if(location.pathname !== "/documents-acceptance")
      window.addEventListener("legalDocumentsAcceptanceRequired", handler);
    return ()=>
    {
      window.removeEventListener("legalDocumentsAcceptanceRequired", handler);
    }
  },[navigate, location.pathname, location.search, location.hash])
  return (
    <main className="app">
      <Outlet />
    </main>
  );
}
function App() {
  return (
    <AuthProvider>
      <RouterProvider router={router} />
    </AuthProvider>
  );
}
export default App;