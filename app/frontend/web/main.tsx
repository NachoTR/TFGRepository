import React from 'react';
import { createRoot } from 'react-dom/client';
import App from './App';
import './App.css';
import { UserProvider } from './context/user/UserProvider';
import { BrowserRouter } from "react-router-dom";
import { QueryClientProvider } from "@tanstack/react-query";
import { queryClient } from "./lib/queryClient";
import "./shared/styles/global.css"


createRoot(document.getElementById('root')!).render(
    <React.StrictMode>
        <BrowserRouter>
            <UserProvider>
                <QueryClientProvider client={queryClient}>
                    <App />
                </QueryClientProvider>
            </UserProvider>
        </BrowserRouter>
    </React.StrictMode>
);