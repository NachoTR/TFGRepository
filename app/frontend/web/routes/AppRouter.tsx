import React from 'react';
import { Routes, Route, Navigate } from "react-router-dom";
import CreateProfile from '../features/create-profile/pages/CreateProfilePage';
import AccountCreatedPage from "../features/create-profile/pages/AccountCreatedPage";
import { useUser } from "../context/user/useUser";
import EditProfilePage from '../features/edit-profile/pages/EditProfilePage';
import MainLayout from "../shared/layout/MainLayout";
import NotFoundPage from "../shared/pages/NotFoundPage";
import ProtectedRoute from "./ProtectedRoute";
import MainMenuPage from "../features/main-menu/pages/MainMenuPage";
import { ROUTES } from "./routes";


const AppRouter: React.FC = () => {
    const { userId } = useUser();
    return (
  
          

            <main>
                <Routes>

                    <Route
                    path={ROUTES.CREATE_ACCOUNT}
                        element={
                            userId
                                ? <Navigate to={ROUTES.MAIN_MENU} replace />
                                : <CreateProfile />
                        }
                    />
                    <Route element={<MainLayout />}>

                        <Route
                        path={ROUTES.EDIT_PROFILE}
                            element={
                                <ProtectedRoute>
                                    <EditProfilePage />
                                </ProtectedRoute>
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
                </Routes>
            </main>
      
    );
};

export default AppRouter;