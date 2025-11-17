import { useState } from 'react';
import { useAuth } from '../contexts/AuthContext';
import Input from '../components/Input';
import Button from '../components/Button';
import { MessageSquare } from 'lucide-react';

export default function LoginScreen({ onNavigate }) {
  const { login, register } = useAuth();
  const [isLogin, setIsLogin] = useState(true);
  const [formData, setFormData] = useState({
    email: '',
    password: '',
    username: '',
    firstName: '',
    lastName: ''
  });
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const handleChange = (field) => (e) => {
    setFormData({ ...formData, [field]: e.target.value });
    setError('');
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError('');
    setLoading(true);

    try {
      if (isLogin) {
        const result = await login(formData.email, formData.password);
        if (!result.success) {
          setError(result.error);
        }
      } else {
        const result = await register({
          email: formData.email,
          password: formData.password,
          username: formData.username,
          firstName: formData.firstName,
          lastName: formData.lastName
        });
        if (!result.success) {
          setError(result.error);
        }
      }
    } catch (err) {
      setError('Įvyko klaida. Bandykite dar kartą.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="min-h-screen bg-gradient-to-br from-green-50 to-yellow-50 flex items-center justify-center p-4">
      <div className="w-full max-w-md">
        {/* Logo/Header */}
        <div className="text-center mb-8">
          <div className="inline-flex items-center justify-center w-16 h-16 bg-green-500 rounded-full mb-4">
            <MessageSquare className="text-white" size={32} />
          </div>
          <h1 className="text-3xl font-bold text-gray-900 mb-2">Debate League</h1>
          <p className="text-gray-600">Prisijunkite ir pradėkite debatus</p>
        </div>

        {/* Form Card */}
        <div className="bg-white rounded-lg shadow-xl p-8">
          <div className="flex mb-6">
            <button
              onClick={() => {
                setIsLogin(true);
                setError('');
              }}
              className={`flex-1 py-2 text-center font-medium transition-all ${
                isLogin
                  ? 'text-green-600 border-b-2 border-green-600'
                  : 'text-gray-500 border-b-2 border-transparent hover:text-gray-700'
              }`}
            >
              Prisijungti
            </button>
            <button
              onClick={() => {
                setIsLogin(false);
                setError('');
              }}
              className={`flex-1 py-2 text-center font-medium transition-all ${
                !isLogin
                  ? 'text-green-600 border-b-2 border-green-600'
                  : 'text-gray-500 border-b-2 border-transparent hover:text-gray-700'
              }`}
            >
              Registruotis
            </button>
          </div>

          <form onSubmit={handleSubmit}>
            {!isLogin && (
              <>
                <Input
                  label="Vartotojo vardas"
                  type="text"
                  value={formData.username}
                  onChange={handleChange('username')}
                  placeholder="username"
                  required
                />
                <div className="grid grid-cols-2 gap-4">
                  <Input
                    label="Vardas"
                    type="text"
                    value={formData.firstName}
                    onChange={handleChange('firstName')}
                    placeholder="Jonas"
                    required
                  />
                  <Input
                    label="Pavardė"
                    type="text"
                    value={formData.lastName}
                    onChange={handleChange('lastName')}
                    placeholder="Jonaitis"
                    required
                  />
                </div>
              </>
            )}

            <Input
              label="El. paštas"
              type="email"
              value={formData.email}
              onChange={handleChange('email')}
              placeholder="jonas@example.com"
              required
            />

            <Input
              label="Slaptažodis"
              type="password"
              value={formData.password}
              onChange={handleChange('password')}
              placeholder="••••••••"
              required
            />

            {error && (
              <div className="mb-4 p-3 bg-red-100 border border-red-300 text-red-700 rounded-lg text-sm">
                {error}
              </div>
            )}

            <Button
              type="submit"
              variant="primary"
              className="w-full"
              disabled={loading}
            >
              {loading ? (
                <div className="flex items-center justify-center">
                  <div className="animate-spin rounded-full h-5 w-5 border-b-2 border-white"></div>
                </div>
              ) : (
                isLogin ? 'Prisijungti' : 'Registruotis'
              )}
            </Button>
          </form>
        </div>

        {/* Footer */}
        <p className="text-center text-gray-600 text-sm mt-6">
          Prisijungdami sutinkate su naudojimo sąlygomis
        </p>
      </div>
    </div>
  );
}
