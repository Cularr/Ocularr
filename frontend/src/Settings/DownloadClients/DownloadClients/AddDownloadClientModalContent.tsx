import React from 'react';
import Alert from 'Components/Alert';
import Button from 'Components/Link/Button';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import {
  OTHER_PROTOCOL_KINDS,
  useProtocolGroups,
} from 'DownloadClient/useDownloadProtocols';
import { kinds } from 'Helpers/Props';
import { SelectedSchema } from 'Settings/useProviderSchema';
import translate from 'Utilities/String/translate';
import AddDownloadClientItem from './AddDownloadClientItem';
import { useDownloadClientSchema } from './useDownloadClients';
import styles from './AddDownloadClientModalContent.module.css';

export interface AddDownloadClientModalContentProps {
  onDownloadClientSelect: (selectedSchema: SelectedSchema) => void;
  onModalClose: () => void;
}

function AddDownloadClientModalContent({
  onDownloadClientSelect,
  onModalClose,
}: AddDownloadClientModalContentProps) {
  const { isSchemaLoading, isSchemaFetched, schemaError, schema } =
    useDownloadClientSchema();

  const { groups, isProtocolsLoading, isProtocolsFetched, protocolsError } =
    useProtocolGroups(schema);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>{translate('AddDownloadClient')}</ModalHeader>

      <ModalBody>
        {isSchemaLoading || isProtocolsLoading ? <LoadingIndicator /> : null}

        {!isSchemaLoading &&
        !isProtocolsLoading &&
        (!!schemaError || !!protocolsError) ? (
          <Alert kind={kinds.DANGER}>
            {translate('AddDownloadClientError')}
          </Alert>
        ) : null}

        {isSchemaFetched &&
        isProtocolsFetched &&
        !schemaError &&
        !protocolsError ? (
          <div className={styles.downloadClients}>
            <div className={styles.groupLegend}>{translate('Usenet')}</div>

            <div>
              {groups.usenet.map((downloadClient) => (
                <AddDownloadClientItem
                  key={downloadClient.implementation}
                  {...downloadClient}
                  implementation={downloadClient.implementation}
                  onDownloadClientSelect={onDownloadClientSelect}
                />
              ))}
            </div>

            <div className={styles.groupLegend}>{translate('Torrents')}</div>

            <div>
              {groups.torrent.map((downloadClient) => (
                <AddDownloadClientItem
                  key={downloadClient.implementation}
                  {...downloadClient}
                  implementation={downloadClient.implementation}
                  onDownloadClientSelect={onDownloadClientSelect}
                />
              ))}
            </div>

            {OTHER_PROTOCOL_KINDS.map(({ kind, label }) =>
              groups[kind].length ? (
                <React.Fragment key={kind}>
                  <div className={styles.groupLegend}>{translate(label)}</div>

                  <div>
                    {groups[kind].map((downloadClient) => (
                      <AddDownloadClientItem
                        key={downloadClient.implementation}
                        {...downloadClient}
                        implementation={downloadClient.implementation}
                        onDownloadClientSelect={onDownloadClientSelect}
                      />
                    ))}
                  </div>
                </React.Fragment>
              ) : null
            )}
          </div>
        ) : null}
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>{translate('Close')}</Button>
      </ModalFooter>
    </ModalContent>
  );
}

export default AddDownloadClientModalContent;
