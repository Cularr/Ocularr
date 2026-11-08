import React, { useMemo } from 'react';
import useDownloadProtocols from 'DownloadClient/useDownloadProtocols';
import FilterBuilderRowValue, {
  FilterBuilderRowValueProps,
} from './FilterBuilderRowValue';

type ProtocolFilterBuilderRowValueProps<T> = Omit<
  FilterBuilderRowValueProps<T, string, string>,
  'tagList'
>;

function ProtocolFilterBuilderRowValue<T>(
  props: ProtocolFilterBuilderRowValueProps<T>
) {
  const { data } = useDownloadProtocols();

  const protocols = useMemo(() => {
    return data.map(({ protocol, name }) => ({ id: protocol, name }));
  }, [data]);

  return <FilterBuilderRowValue tagList={protocols} {...props} />;
}

export default ProtocolFilterBuilderRowValue;
