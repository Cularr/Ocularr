import React from 'react';
import NotFound from 'Components/NotFound';
import translate from 'Utilities/String/translate';

function NotAvailable() {
  return <NotFound message={translate('PageNotAvailableYet')} />;
}

export default NotAvailable;
