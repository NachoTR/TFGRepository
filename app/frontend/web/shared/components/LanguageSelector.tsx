import { useUser } from "../../context/user/useUser";
import { translations, type Language } from "../../utils/i18n";

export default function LanguageSelector() {
    const { preferredLanguage, setPreferredLanguage } = useUser();
    const t = translations[preferredLanguage];

    const handleChange = (e: React.ChangeEvent<HTMLSelectElement>) => {
        const newLanguage = e.target.value as Language;
        setPreferredLanguage(newLanguage);
    };

    return (
        <div className="flex justify-start mb-4">
            <label

                className="mr-2 text-sm font-medium"
               
            >
                
                {t.languageToggle}
            </label>

            <select
                value={preferredLanguage}
                onChange={handleChange}
                className="border rounded px-2 py-1 text-sm"
            >
                <option value="es">Español</option>
                <option value="en">English</option>
            </select>
        </div>
    );
}