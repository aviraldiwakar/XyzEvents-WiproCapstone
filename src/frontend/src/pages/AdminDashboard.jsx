import { useEffect, useState } from 'react';
import api from '../api/client';

export default function AdminDashboard() {
    const [users, setUsers] = useState([]);
    const [report, setReport] = useState([]);
    const [summary, setSummary] = useState(null);
    const [message, setMessage] = useState('');

    const loadData = async () => {
        try {
            const [uRes, rRes, sRes] = await Promise.all([
                api.get('/admin/users'),
                api.get('/reports/attendance'),
                api.get('/reports/dashboard'),
            ]);
            setUsers(uRes.data);
            setReport(rRes.data);
            setSummary(sRes.data);
        } catch {
            setMessage('Failed to load admin data.');
        }
    };

    useEffect(() => {
        loadData();
    }, []);

    const handleRoleChange = async (userId, role) => {
        try {
            const { data } = await api.patch(`/admin/users/${userId}/role`, { role });
            setMessage(data.message);
            loadData();
        } catch (err) {
            setMessage(err.response?.data?.message || 'Role update failed.');
        }
    };

    const handleToggleStatus = async (userId) => {
        try {
            const { data } = await api.patch(`/admin/users/${userId}/toggle-status`);
            setMessage(data.message);
            loadData();
        } catch {
            setMessage('Status update failed.');
        }
    };

    return (
        <div className="max-w-6xl mx-auto p-6 space-y-8">
            <h1 className="text-2xl font-bold text-slate-800">Super Admin Dashboard</h1>

            {message && (
                <div className="p-3 rounded-lg bg-indigo-50 text-indigo-800 border border-indigo-200 text-sm">
                    {message}
                </div>
            )}

            {summary && (
                <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
                    {[
                        ['Total Users', users.length],
                        ['Total Events', summary.totalEvents],
                        ['Confirmed Bookings', summary.totalConfirmedBookings],
                        ['Active Waitlist', summary.activeWaitlistCount],
                    ].map(([label, val]) => (
                        <div key={label} className="bg-white rounded-xl border border-slate-200 p-4">
                            <p className="text-xs text-slate-500">{label}</p>
                            <p className="text-2xl font-bold text-slate-800 mt-1">{val}</p>
                        </div>
                    ))}
                </div>
            )}

            {/* User & Role Management */}
            <section className="bg-white rounded-xl border border-slate-200 p-6">
                <h2 className="text-lg font-semibold text-slate-800 mb-4">User & Role Management</h2>
                <div className="overflow-x-auto">
                    <table className="w-full text-sm text-left">
                        <thead className="bg-slate-50 text-slate-600 border-b">
                        <tr>
                            <th className="py-2.5 px-3">Name</th>
                            <th className="py-2.5 px-3">Email</th>
                            <th className="py-2.5 px-3">Role</th>
                            <th className="py-2.5 px-3">Status</th>
                            <th className="py-2.5 px-3 text-right">Action</th>
                        </tr>
                        </thead>
                        <tbody className="divide-y">
                        {users.map((u) => (
                            <tr key={u.id}>
                                <td className="py-2.5 px-3 font-medium text-slate-800">{u.fullName}</td>
                                <td className="py-2.5 px-3 text-slate-600">{u.email}</td>
                                <td className="py-2.5 px-3">
                                    <select
                                        value={u.roles[0] || 'Participant'}
                                        onChange={(e) => handleRoleChange(u.id, e.target.value)}
                                        className="border border-slate-300 rounded px-2 py-1 text-xs bg-white"
                                    >
                                        <option value="Participant">Participant</option>
                                        <option value="Organiser">Organiser</option>
                                        <option value="SuperAdmin">SuperAdmin</option>
                                    </select>
                                </td>
                                <td className="py-2.5 px-3">
                    <span
                        className={`px-2 py-0.5 rounded-full text-xs font-medium ${
                            u.isActive ? 'bg-emerald-50 text-emerald-700' : 'bg-red-50 text-red-700'
                        }`}
                    >
                      {u.isActive ? 'Active' : 'Inactive'}
                    </span>
                                </td>
                                <td className="py-2.5 px-3 text-right">
                                    <button
                                        onClick={() => handleToggleStatus(u.id)}
                                        className="text-indigo-600 hover:underline text-xs font-medium cursor-pointer"
                                    >
                                        {u.isActive ? 'Deactivate' : 'Activate'}
                                    </button>
                                </td>
                            </tr>
                        ))}
                        </tbody>
                    </table>
                </div>
            </section>

            {/* Attendance & Occupancy Report */}
            <section className="bg-white rounded-xl border border-slate-200 p-6">
                <h2 className="text-lg font-semibold text-slate-800 mb-4">Attendance & Occupancy Report</h2>
                <div className="overflow-x-auto">
                    <table className="w-full text-sm text-left">
                        <thead className="bg-slate-50 text-slate-600 border-b">
                        <tr>
                            <th className="py-2.5 px-3">Event</th>
                            <th className="py-2.5 px-3">Status</th>
                            <th className="py-2.5 px-3">Capacity</th>
                            <th className="py-2.5 px-3">Confirmed</th>
                            <th className="py-2.5 px-3">Attended</th>
                            <th className="py-2.5 px-3">Occupancy</th>
                        </tr>
                        </thead>
                        <tbody className="divide-y">
                        {report.map((r) => (
                            <tr key={r.id}>
                                <td className="py-2.5 px-3 font-medium text-slate-800">{r.title}</td>
                                <td className="py-2.5 px-3 text-slate-600">{r.status}</td>
                                <td className="py-2.5 px-3 text-slate-600">{r.capacity}</td>
                                <td className="py-2.5 px-3 text-slate-600">{r.confirmed}</td>
                                <td className="py-2.5 px-3 text-slate-600">{r.attended}</td>
                                <td className="py-2.5 px-3 font-medium text-indigo-700">
                                    {r.occupancyRatePercent}%
                                </td>
                            </tr>
                        ))}
                        </tbody>
                    </table>
                </div>
            </section>
        </div>
    );
}