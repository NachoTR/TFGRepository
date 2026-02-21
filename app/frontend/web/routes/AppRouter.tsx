import React from 'react';
import CreateProfile from '../features/create-profile/pages/CreateProfilePage';

const AppRouter: React.FC = () => {
    return (
        <div className="container">
            <header className="py-4">
                <h1 className="text-2xl font-semibold">Acoustic Preference Study</h1>
            </header>

            <main>
                <CreateProfile />
            </main>
        </div>
    );
};

export default AppRouter;