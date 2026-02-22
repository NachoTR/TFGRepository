import React from 'react';
import { createRoot } from 'react-dom/client';
import App from './App';
import './App.css';
import { UserProvider } from './context/user/UserProvider';

createRoot(document.getElementById('root')!).render(
    <React.StrictMode>
        <UserProvider>
            <App />
        </UserProvider>
    </React.StrictMode>
);