import React from 'react';
import { Routes, Route, Navigate } from "react-router-dom";
import CreateProfile from '../features/create-profile/pages/CreateProfilePage';
import AccountCreatedPage from "../features/create-profile/pages/AccountCreatedPage";
import { useUser } from "../context/user/useUser";
import EditProfilePage from '../features/edit-profile/pages/EditProfilePage';

const AppRouter: React.FC = () => {
    const { userId } = useUser();
    return (
        <div className="container">
            <header className="py-4">
                <h1 className="text-2xl font-semibold">Acoustic Preference Study</h1>
            </header>

            <main>
                <Routes>
                    <Route
                        path="/"
                        element={
                            userId
                                ? <Navigate to="/account-created" replace />
                                : <CreateProfile />
                        }
                    />

                    <Route
                        path="/account-created"
                        element={
                            userId
                                ? <AccountCreatedPage />
                                : <Navigate to="/" replace />
                        }
                    />

                    <Route
                        path="/edit-profile"
                        element={
                            userId
                                ? <EditProfilePage />
                                : <Navigate to="/" replace />
                        }
                    />
                </Routes>
            </main>
        </div>
    );
};

export default AppRouter;