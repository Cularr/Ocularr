import React from 'react';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';

const PAGE_COUNTS = [30, 200, 1000];

interface QualityDefinitionLimitsProps {
  bytes: number | null;
  message: string;
}

function QualityDefinitionLimits(props: QualityDefinitionLimitsProps) {
  const { bytes, message } = props;

  if (bytes == null) {
    return <div>{message}</div>;
  }

  return (
    <div>
      {PAGE_COUNTS.map((pages) => (
        <div key={pages}>
          {translate('SizeLimitPagesExample', {
            pages,
            size: formatBytes(bytes * pages),
          })}
        </div>
      ))}
    </div>
  );
}

export default QualityDefinitionLimits;
