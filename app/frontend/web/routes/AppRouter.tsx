import React from 'react';
import { Routes, Route, Navigate } from "react-router-dom";
import CreateProfile from '../features/create-profile/pages/CreateProfilePage';
import AccountCreatedPage from "../features/create-profile/pages/AccountCreatedPage";
import { useUser } from "../context/user/useUser";
import EditProfilePage from '../features/edit-profile/pages/EditProfilePage';
import MainLayout from "../shared/layout/MainLayout";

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
                                ? <Navigate to="/account-created" replace />
                                : <CreateProfile />
                        }
                    />
                   <Route element={<MainLayout />}>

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

                   </Route>
                </Routes>
            </main>
        </div>
    );
};

export default AppRouter;