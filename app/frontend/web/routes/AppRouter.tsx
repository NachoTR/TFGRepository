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


const AppRouter: React.FC = () => {
    const { userId } = useUser();
    return (
        <div className="container">
          

            <main>
                <Routes>

                    <Route
                        path="/"
                        element={
                            userId
                                ? <Navigate to="/main-menu" replace />
                                : <CreateProfile />
                        }
                    />
                    <Route element={<MainLayout />}>

                        <Route
                            path="/edit-profile"
                            element={
                                <ProtectedRoute>
                                    <EditProfilePage />
                                </ProtectedRoute>
                            }
                        />

                        <Route
                            path="/main-menu"
                            element={
                                <ProtectedRoute>
                                    <MainMenuPage />
                                </ProtectedRoute>
                            }
                        />

                    </Route>

                    <Route path="*" element={<NotFoundPage />} />
                </Routes>
            </main>
        </div>
    );
};

export default AppRouter;