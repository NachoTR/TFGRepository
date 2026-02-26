import React from 'react';
import { Routes, Route, Navigate } from "react-router-dom";
import CreateProfile from '../features/create-profile/pages/CreateProfilePage';
import AccountCreatedPage from "../features/create-profile/pages/AccountCreatedPage";

const AppRouter: React.FC = () => {
    return (
        <div className="container">
            <header className="py-4">
                <h1 className="text-2xl font-semibold">Acoustic Preference Study</h1>
            </header>

            <main>
                <Routes>
                    <Route path="/" element={<CreateProfile />} />
                    <Route path="/account-created" element={<AccountCreatedPage />} />
                    <Route path="*" element={<Navigate to="/" replace />} />
                </Routes>
            </main>
        </div>
    );
};

export default AppRouter;