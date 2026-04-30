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
        <div>
            
            <div>
                <label className="text-sm font-medium block">
                    Idioma/Language
                </label>
            </div>

          
            <div>
                <select
                    value={preferredLanguage}
                    onChange={handleChange}
                    className="border rounded px-2 py-1 text-sm block"
                >
                    <option value="es">Español</option>
                    <option value="va">Valencià</option>
                    <option value="en">English</option>
                </select>
            </div>
        </div>
    );
}