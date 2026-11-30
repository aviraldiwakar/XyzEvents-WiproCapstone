import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';

export default function Navbar() {
    const { user, logout, hasRole } = useAuth();
    const navigate = useNavigate();

    const handleLogout = () => {
        logout();
        navigate('/login');
    };

    return (
        <nav className="bg-slate-900 text-white shadow">
            <div className="max-w-6xl mx-auto px-4 py-3 flex items-center justify-between">
                <Link to="/events" className="text-lg font-bold tracking-tight text-indigo-400">
                    XYZ Events
                </Link>

                <div className="flex items-center gap-5 text-sm">
                    {user ? (
                        <>
                            <Link to="/events" className="hover:text-indigo-300">
                                Browse Events
                            </Link>
                            <Link to="/my-bookings" className="hover:text-indigo-300">
                                My Bookings
                            </Link>
                            {hasRole('Organiser', 'SuperAdmin') && (
                                <Link to="/organiser" className="hover:text-indigo-300">
                                    Organiser Panel
                                </Link>
                            )}
                            {hasRole('SuperAdmin') && (
                                <Link to="/admin" className="hover:text-indigo-300">
                                    Admin Panel
                                </Link>
                            )}
                            <span className="text-slate-400 border-l border-slate-700 pl-4">
                {user.fullName} ({user.roles[0]})
              </span>
                            <button
                                onClick={handleLogout}
                                className="bg-red-600 hover:bg-red-700 px-3 py-1 rounded text-xs font-medium cursor-pointer"
                            >
                                Logout
                            </button>
                        </>
                    ) : (
                        <>
                            <Link to="/login" className="hover:text-indigo-300">
                                Login
                            </Link>
                            <Link
                                to="/register"
                                className="bg-indigo-600 hover:bg-indigo-700 px-3 py-1.5 rounded font-medium"
                            >
                                Register
                            </Link>
                        </>
                    )}
                </div>
            </div>
        </nav>
    );
}