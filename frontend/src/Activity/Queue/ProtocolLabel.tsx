import React from 'react';
import Label, { LabelProps } from 'Components/Label';
import DownloadProtocol from 'DownloadClient/DownloadProtocol';
import useDownloadProtocols from 'DownloadClient/useDownloadProtocols';
import styles from './ProtocolLabel.module.css';

interface ProtocolLabelProps
  extends Omit<LabelProps, 'children' | 'className'> {
  protocol: DownloadProtocol;
}

function ProtocolLabel({ protocol, ...otherProps }: ProtocolLabelProps) {
  const { data } = useDownloadProtocols();
  const protocolName =
    protocol === 'usenet'
      ? 'nzb'
      : data.find((p) => p.protocol === protocol)?.name ?? protocol;

  return (
    <Label
      className={
        protocol === 'usenet' || protocol === 'torrent'
          ? styles[protocol]
          : styles.unknown
      }
      {...otherProps}
    >
      <span className={styles.text}>{protocolName}</span>
    </Label>
  );
}

export default ProtocolLabel;
