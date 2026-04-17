import React from 'react';
import { Routes, Route, Navigate } from "react-router-dom";
import CreateProfile from '../features/create-profile/pages/CreateProfilePage';
import { useUser } from "../context/user/useUser";
import MainLayout from "../shared/layout/MainLayout";
import NotFoundPage from "../shared/pages/NotFoundPage";
import ProtectedRoute from "./ProtectedRoute";
import MainMenuPage from "../features/main-menu/pages/MainMenuPage";
import { ROUTES } from "./routes";
import { SurveyIntroPage }  from "../features/surveys/pages/SurveyIntroPage";
import SurveyIterationPage from "../features/surveys/pages/SurveyIterationPage";
import ErrorPage from "../shared/pages/ErrorPage";



const AppRouter: React.FC = () => {
    const { userId } = useUser();
    return (
  
            <main>
                <Routes>

                  <Route element={<MainLayout />}>

                        <Route
                        path={ROUTES.SURVEY_INTRO_BASE}
                            element={
                                <ProtectedRoute>
                                    <SurveyIntroPage />
                                </ProtectedRoute>
                        }
                        />

                        <Route
                        path={ROUTES.SURVEY_ITERATION_BASE}
                            element={
                                <ProtectedRoute>
                                   <SurveyIterationPage />
                                </ProtectedRoute>
                        }
                        />

                        <Route
                        path={ROUTES.CREATE_ACCOUNT}
                             element={
                                 userId
                                 ? <Navigate to={ROUTES.MAIN_MENU} replace />
                                 : <CreateProfile />
                        }
                        />
                   

                        <Route
                        path={ROUTES.MAIN_MENU}
                            element={
                                <ProtectedRoute>
                                    <MainMenuPage />
                                </ProtectedRoute>
                        }
                        />

                  </Route>

                <Route path={ROUTES.NOT_FOUND} element={<NotFoundPage />} />
                <Route path={ROUTES.ERROR} element={<ErrorPage />} />
                </Routes>
            </main>
      
    );
};

export default AppRouter;