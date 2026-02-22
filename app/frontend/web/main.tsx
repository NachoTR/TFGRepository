import React from 'react';
import { createRoot } from 'react-dom/client';
import App from './App';
import './App.css';
import { UserProvider } from './context/user/UserProvider';
import { BrowserRouter } from "react-router-dom";

createRoot(document.getElementById('root')!).render(
    <React.StrictMode>
        <BrowserRouter>
            <UserProvider>
                <App />
            </UserProvider>
        </BrowserRouter>
    </React.StrictMode>
);