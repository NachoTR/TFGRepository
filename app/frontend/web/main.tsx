import React from 'react';
import { createRoot } from 'react-dom/client';
import App from './App';
import './AppStyles.css';
import { UserProvider } from './context/user/UserProvider';
import { BrowserRouter } from "react-router-dom";
import { QueryClientProvider } from "@tanstack/react-query";
import { queryClient } from "./lib/queryClient";
import "./shared/styles/globalStyles.css"
import { ErrorHandlerProvider } from "./ErrorHandlerProvider"; 


createRoot(document.getElementById('root')!).render(
    <React.StrictMode>
        <BrowserRouter basename={import.meta.env.VITE_BASE_PATH}>
        <QueryClientProvider client={queryClient}>
          <UserProvider>
            <ErrorHandlerProvider>
              <App />
            </ErrorHandlerProvider>
          </UserProvider>
        </QueryClientProvider>       
      </BrowserRouter>
    </React.StrictMode>
);