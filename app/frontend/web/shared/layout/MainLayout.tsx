import { Outlet } from "react-router-dom";
import TopBar from "../components/TopBar";

export default function MainLayout() {
    return (
        <div>
            <TopBar />

            <main className="p-6">
                <Outlet />
            </main>
        </div>
    );
}